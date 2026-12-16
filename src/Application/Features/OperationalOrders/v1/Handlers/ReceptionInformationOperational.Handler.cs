using MediatR;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Operations;
using ERP.Core.Database.Domain.Entities.Warehouse;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Features.OperationalOrders.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.OperationalOrders.v1.Handlers
{
    public class ReceptionInformationOperationalHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager)
        : BaseValidatorHandler<ReceptionInformationOperationalCommand, Unit>(_unitOfWork, _errorManager)
    {
        private const string AutoDucaTotalsMarker = "[AUTO-DUCA-TOTALES]";

        public override async Task<Unit> Handle(ReceptionInformationOperationalCommand request, CancellationToken cancellationToken)
        {
            #region Validación de acceso

            var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode, cancellationToken);

            if (!access.IsSuccess)
            {
                return access.ErrorResponse!;
            }

            #endregion

            #region Cargar la orden operacional

            var operationalOrder = await _unitOfWork.OperationalOrders.Entities
                .Include(po => po.Reception)
                .Include(po => po.Consignees)
                    .ThenInclude(c => c.Customer)
                .Include(po => po.AssignmentOperationals)
                .Where(po => po.Id == request.OperationalOrderId)
                .FirstOrDefaultAsync(cancellationToken);

            if (operationalOrder is null)
            {
                return _errorManager.ThrowNotFound<Unit>(
                    $"Operational order with ID {request.OperationalOrderId} not found.",
                    "ERP:01");
            }

            #endregion

            var validMerchandises = (request.Merchandises ?? [])
                .Where(m => m.MerchandiseId.HasValue
                            || m.MerchandisePresentationId.HasValue
                            || !string.IsNullOrWhiteSpace(m.MerchandiseDescription))
                .ToList();

            var touchesConsignees = request.Consignees is { Count: > 0 };
            var touchesRemoveConsignees = request.RemoveConsignees is { Count: > 0 };
            var touchesBillingMode = request.BillingMode.HasValue;
            var touchesAgency = request.AgencyId.HasValue;
            var touchesMerchandises = validMerchandises.Count > 0;
            var touchesTotals = request.MerchandiseWeight.HasValue || request.PackageAmount.HasValue;

            #region Consignatarios / cliente (flujo DUCA multi-cliente)

            var consigneeResult = await SyncConsigneesAsync(operationalOrder, request, touchesConsignees, touchesBillingMode, touchesAgency, touchesMerchandises, cancellationToken);
            if (!consigneeResult.IsSuccess)
            {
                return (Unit)consigneeResult.ErrorResponse!;
            }

            #endregion

            #region Campos escalares de la orden

            if (request.MerchandiseWeight.HasValue)
                operationalOrder.TotalWeight = request.MerchandiseWeight;
            if (request.PackageAmount.HasValue)
                operationalOrder.TotalPackagesCount = request.PackageAmount;
            operationalOrder.ShippingCompany = request.ShippingCompany ?? operationalOrder.ShippingCompany;
            operationalOrder.Sender = request.Sender ?? operationalOrder.Sender;
            if (request.Description is not null)
                operationalOrder.Description = request.Description;
            operationalOrder.IsInTransit = request.IsInTransit ?? operationalOrder.IsInTransit;
            operationalOrder.IsAlerted = request.IsAlerted ?? operationalOrder.IsAlerted;

            if (!string.IsNullOrWhiteSpace(request.DocumentNumber))
            {
                operationalOrder.DocumentNumber = request.DocumentNumber.Trim();

                if (operationalOrder.Reception is not null)
                {
                    var snakeOptions = new JsonSerializerOptions
                    {
                        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
                    };

                    var additional = string.IsNullOrWhiteSpace(operationalOrder.Reception.AdditionalData)
                        ? new AdditionalReceptionEntranceData()
                        : (JsonSerializer.Deserialize<AdditionalReceptionEntranceData>(
                            operationalOrder.Reception.AdditionalData, snakeOptions)
                            ?? new AdditionalReceptionEntranceData());

                    var documentEntry = additional.DocumentNumbers
                        .FirstOrDefault(d => d.OperationalOrderId == operationalOrder.Id);

                    if (documentEntry is not null)
                    {
                        documentEntry.DocumentNumbers = request.DocumentNumber.Trim();
                        documentEntry.DocumentType = operationalOrder.DocumentType;
                    }
                    else
                    {
                        additional.DocumentNumbers.Add(new DocumentInformation
                        {
                            DocumentId = Guid.NewGuid(),
                            OperationalOrderId = operationalOrder.Id,
                            DocumentType = operationalOrder.DocumentType,
                            DocumentNumbers = request.DocumentNumber.Trim()
                        });
                    }

                    operationalOrder.Reception.AdditionalData =
                        JsonSerializer.Serialize(additional, snakeOptions);

                    await _unitOfWork.ReceptionEntrance.UpdateAsync(operationalOrder.Reception);
                }
            }

            #endregion

            #region Crear/actualizar asignaciones operacionales

            var merchandiseNames = new Dictionary<Guid, string>();
            var presentationNames = new Dictionary<Guid, string>();

            if (touchesMerchandises)
            {
                var upsertResult = await UpsertMerchandisesAsync(
                    operationalOrder,
                    validMerchandises,
                    access.User.Id,
                    merchandiseNames,
                    presentationNames,
                    cancellationToken);

                if (!upsertResult.IsSuccess)
                {
                    return (Unit)upsertResult.ErrorResponse!;
                }

                operationalOrder.Status = OperationalOrderStatus.Assignment;
            }

            if (touchesMerchandises || touchesRemoveConsignees)
            {
                operationalOrder.HasAssignmentOperationalActive =
                    operationalOrder.AssignmentOperationals.Any(IsActiveAssignment);
            }

            #endregion

            #region Totales DUCA vs mercancías (Description)

            if (touchesTotals || touchesMerchandises || touchesRemoveConsignees || request.Description is not null)
            {
                await EnsureCatalogNamesAsync(
                    operationalOrder,
                    merchandiseNames,
                    presentationNames,
                    cancellationToken);

                ApplyTotalsDifferenceToDescription(
                    operationalOrder,
                    merchandiseNames,
                    presentationNames);
            }

            #endregion

            #region Persistir

            await _unitOfWork.OperationalOrders.UpdateAsync(operationalOrder);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return Unit.Value;

            #endregion
        }

        #region Consignatarios

        private async Task<Result> SyncConsigneesAsync(
            OperationalOrder operationalOrder,
            ReceptionInformationOperationalCommand request,
            bool touchesConsignees,
            bool touchesBillingMode,
            bool touchesAgency,
            bool touchesMerchandises,
            CancellationToken cancellationToken)
        {
            var removeCustomerIds = (request.RemoveConsignees ?? [])
                .Where(id => id != Guid.Empty)
                .Distinct()
                .ToList();

            var requestedCustomerIds = (request.Consignees ?? [])
                .Where(c => c.CustomerId != Guid.Empty)
                .Select(c => c.CustomerId)
                .Distinct()
                .ToList();

            var activeConsignees = operationalOrder.Consignees
                .Where(c => c.DeletedAt == null)
                .DistinctBy(c => c.Id)
                .ToList();

            // Un cliente no puede eliminarse y agregarse/referenciarse en el mismo PATCH.
            var referencedCustomerIds = requestedCustomerIds
                .Concat((request.Merchandises ?? [])
                    .Where(m => m.ConsigneeCustomerId.HasValue && m.ConsigneeCustomerId.Value != Guid.Empty)
                    .Select(m => m.ConsigneeCustomerId!.Value))
                .Distinct()
                .ToList();

            var conflictingCustomerIds = removeCustomerIds.Intersect(referencedCustomerIds).ToList();
            if (conflictingCustomerIds.Count > 0)
            {
                return Result.Failure(_errorManager.ThrowBadRequest<Unit>(
                    "Un cliente indicado para eliminar también fue enviado como consignatario o dueño de mercancía.",
                    "ERP:CONSIGNEE_REMOVED_AND_REFERENCED"));
            }

            // --- Baja lógica en cascada de consignatarios ---

            if (removeCustomerIds.Count > 0)
            {
                var consigneeCustomerById = activeConsignees.ToDictionary(c => c.Id, c => c.CustomerId);
                var distinctBeforeRemoval = activeConsignees
                    .Select(c => c.CustomerId)
                    .Distinct()
                    .ToList();

                Guid? fallbackCustomerIdBeforeRemoval = distinctBeforeRemoval.Count == 1
                    ? distinctBeforeRemoval[0]
                    : null;

                var consigneesToRemove = activeConsignees
                    .Where(c => removeCustomerIds.Contains(c.CustomerId))
                    .ToList();

                foreach (var consignee in consigneesToRemove)
                {
                    var assignmentsToRemove = operationalOrder.AssignmentOperationals
                        .Where(IsActiveAssignment)
                        .Where(a => GetAssignmentCustomerId(a, consigneeCustomerById, fallbackCustomerIdBeforeRemoval) == consignee.CustomerId)
                        .ToList();

                    foreach (var assignment in assignmentsToRemove)
                    {
                        assignment.IsActive = false;
                        assignment.DeletedAt = DateTime.UtcNow;
                        await _unitOfWork.AssignmentOperationals.UpdateAsync(assignment);
                    }

                    consignee.DeletedAt = DateTime.UtcNow;
                    await _unitOfWork.OperationalOrderConsignees.UpdateAsync(consignee);
                    activeConsignees.Remove(consignee);
                }
            }

            // --- Altas de consignatarios ---

            if (touchesConsignees && requestedCustomerIds.Count > 0)
            {
                var existingCustomers = await _unitOfWork.Customers.Entities
                    .Where(c => c.IsActive && requestedCustomerIds.Contains(c.Id))
                    .Select(c => c.Id)
                    .ToListAsync(cancellationToken);

                var missing = requestedCustomerIds.Except(existingCustomers).ToList();
                if (missing.Count > 0)
                {
                    return Result.Failure(_errorManager.ThrowNotFound<Unit>(
                        "Uno o más clientes seleccionados no existen en nuestros registros.",
                        "ERP:CUSTOMER_NOT_FOUND"));
                }

                foreach (var customerId in requestedCustomerIds)
                {
                    if (activeConsignees.Any(c => c.CustomerId == customerId))
                        continue;

                    var consignee = new OperationalOrderConsignee
                    {
                        Id = Guid.NewGuid(),
                        OperationalOrderId = operationalOrder.Id,
                        CustomerId = customerId
                    };

                    await _unitOfWork.OperationalOrderConsignees.RegisterConsignee(consignee);
                    activeConsignees.Add(consignee);
                }
            }

            // Agencia (operativa): solo relevante cuando la facturación es por cliente.
            if (touchesAgency && request.AgencyId.HasValue)
            {
                var agencyExists = await _unitOfWork.Agencies.Entities
                    .AnyAsync(a => a.Id == request.AgencyId.Value && a.DeletedAt == null, cancellationToken);
                if (!agencyExists)
                {
                    return Result.Failure(_errorManager.ThrowNotFound<Unit>(
                        "La agencia seleccionada no existe en nuestros registros.",
                        "ERP:AGENCY_NOT_FOUND"));
                }

                operationalOrder.AgencyId = request.AgencyId.Value;
            }

            if (touchesBillingMode && request.BillingMode.HasValue)
                operationalOrder.BillingMode = request.BillingMode.Value;

            var distinctActiveCustomerIds = activeConsignees
                .Select(c => c.CustomerId)
                .Distinct()
                .ToList();

            // En ByAgency no se fuerza AgencyId; la agencia puede ser cliente en mercancías.
            if (operationalOrder.BillingMode == DucaBillingMode.ByAgency)
            {
                // Sin restricción de IsAgency. La validación fuerte es por mercancía (al agregar mercancías).
                return Result.Success();
            }

            // PerClient: estado final efectivo debe quedar con exactamente 1 cliente activo.
            var shouldValidatePerClient = operationalOrder.BillingMode == DucaBillingMode.PerClient
                && (touchesBillingMode || touchesConsignees || touchesMerchandises || touchesAgency || removeCustomerIds.Count > 0);

            if (shouldValidatePerClient)
            {
                if (distinctActiveCustomerIds.Count != 1)
                {
                    return Result.Failure(_errorManager.ThrowBadRequest<Unit>(
                        "En modo por cliente debe existir exactamente un consignatario activo en la DUCA.",
                        "ERP:PER_CLIENT_SINGLE_CONSIGNEE_REQUIRED"));
                }
            }

            return Result.Success();
        }

        #endregion

        #region Crear mercancías

        private async Task<Result> UpsertMerchandisesAsync(
            OperationalOrder operationalOrder,
            List<MerchandiseCreate> incoming,
            Guid userId,
            Dictionary<Guid, string> merchandiseNames,
            Dictionary<Guid, string> presentationNames,
            CancellationToken cancellationToken)
        {
            // --- Validaciones de catálogo y nombres ---

            merchandiseNames.Clear();
            presentationNames.Clear();

            var presentationIds = incoming
                .Where(m => m.MerchandisePresentationId.HasValue)
                .Select(m => m.MerchandisePresentationId!.Value)
                .Distinct()
                .ToList();

            Dictionary<Guid, Guid> presentationToMerchandise = new();
            if (presentationIds.Count > 0)
            {
                var existingPresentations = await _unitOfWork.MerchandisePresentations.Entities
                    .Where(p => presentationIds.Contains(p.Id))
                    .Select(p => new { p.Id, p.Name, p.MerchandiseId })
                    .ToListAsync(cancellationToken);

                var missing = presentationIds.Except(existingPresentations.Select(p => p.Id)).ToList();
                if (missing.Count > 0)
                {
                    return Result.Failure(_errorManager.ThrowNotFound<Unit>(
                        "Una o más presentaciones de mercadería no existen en el catálogo.",
                        "ERP:MERCHANDISE_PRESENTATION_NOT_FOUND"));
                }

                presentationToMerchandise = existingPresentations.ToDictionary(p => p.Id, p => p.MerchandiseId);
                foreach (var presentation in existingPresentations)
                {
                    presentationNames[presentation.Id] = presentation.Name;
                }

                foreach (var item in incoming.Where(i => i.MerchandisePresentationId.HasValue))
                {
                    var presentationId = item.MerchandisePresentationId!.Value;
                    var merchandiseId = presentationToMerchandise[presentationId];
                    if (item.MerchandiseId.HasValue && item.MerchandiseId.Value != merchandiseId)
                    {
                        return Result.Failure(_errorManager.ThrowBadRequest<Unit>(
                            "La presentación de mercadería no pertenece a la mercadería indicada.",
                            "ERP:MERCHANDISE_PRESENTATION_MISMATCH"));
                    }

                    item.MerchandiseId ??= merchandiseId;
                }
            }

            var merchandiseIds = incoming
                .Where(m => m.MerchandiseId.HasValue)
                .Select(m => m.MerchandiseId!.Value)
                .Distinct()
                .ToList();

            if (merchandiseIds.Count > 0)
            {
                var existingMerchandises = await _unitOfWork.Merchandises.Entities
                    .Where(m => merchandiseIds.Contains(m.Id))
                    .Select(m => new { m.Id, m.Name })
                    .ToListAsync(cancellationToken);

                var missing = merchandiseIds.Except(existingMerchandises.Select(m => m.Id)).ToList();
                if (missing.Count > 0)
                {
                    return Result.Failure(_errorManager.ThrowNotFound<Unit>(
                        "Una o más mercaderías seleccionadas no existen en el catálogo.",
                        "ERP:MERCHANDISE_NOT_FOUND"));
                }

                foreach (var merchandise in existingMerchandises)
                {
                    merchandiseNames[merchandise.Id] = merchandise.Name;
                }
            }

            // --- Consignatarios (estado efectivo) ---

            var activeConsignees = operationalOrder.Consignees
                .Where(c => c.DeletedAt == null)
                .DistinctBy(c => c.Id)
                .ToList();

            var requestedConsigneeIds = incoming
                .Where(m => m.ConsigneeCustomerId.HasValue && m.ConsigneeCustomerId.Value != Guid.Empty)
                .Select(m => m.ConsigneeCustomerId!.Value)
                .Distinct()
                .ToList();

            var missingConsigneeIds = requestedConsigneeIds
                .Where(id => !activeConsignees.Any(c => c.CustomerId == id))
                .ToList();

            if (missingConsigneeIds.Count > 0)
            {
                var existingCustomers = await _unitOfWork.Customers.Entities
                    .Where(c => c.IsActive && missingConsigneeIds.Contains(c.Id))
                    .Select(c => c.Id)
                    .ToListAsync(cancellationToken);

                var missingCustomers = missingConsigneeIds.Except(existingCustomers).ToList();
                if (missingCustomers.Count > 0)
                {
                    return Result.Failure(_errorManager.ThrowNotFound<Unit>(
                        "Uno o más clientes indicados en la mercancía no existen en nuestros registros.",
                        "ERP:CUSTOMER_NOT_FOUND"));
                }

                foreach (var customerId in missingConsigneeIds.Where(id => existingCustomers.Contains(id)))
                {
                    if (activeConsignees.Any(c => c.CustomerId == customerId))
                        continue;

                    var consignee = new OperationalOrderConsignee
                    {
                        Id = Guid.NewGuid(),
                        OperationalOrderId = operationalOrder.Id,
                        CustomerId = customerId
                    };

                    await _unitOfWork.OperationalOrderConsignees.RegisterConsignee(consignee);
                    activeConsignees.Add(consignee);
                }
            }

            var distinctActiveCustomerIds = activeConsignees
                .Select(c => c.CustomerId)
                .Distinct()
                .ToList();

            if (operationalOrder.BillingMode == DucaBillingMode.PerClient && distinctActiveCustomerIds.Count != 1)
            {
                return Result.Failure(_errorManager.ThrowBadRequest<Unit>(
                    "En modo por cliente debe existir exactamente un consignatario activo en la DUCA.",
                    "ERP:PER_CLIENT_SINGLE_CONSIGNEE_REQUIRED"));
            }

            var consigneeCustomerById = activeConsignees.ToDictionary(c => c.Id, c => c.CustomerId);
            Guid? fallbackCustomerId = distinctActiveCustomerIds.Count == 1
                ? distinctActiveCustomerIds[0]
                : null;

            var existingByKey = operationalOrder.AssignmentOperationals
                .Where(IsActiveAssignment)
                .GroupBy(a => BuildMerchandiseKey(
                    a.MerchandiseId,
                    a.MerchandisePresentationId,
                    GetAssignmentCustomerId(a, consigneeCustomerById, fallbackCustomerId),
                    a.MerchandiseDescription))
                .ToDictionary(g => g.Key, g => g.ToList());

            // --- Resolver consignatario efectivo por línea ---

            var prepared = new List<(MerchandiseCreate Item, OperationalOrderConsignee? Consignee, Guid CustomerId)>();

            foreach (var item in incoming)
            {
                OperationalOrderConsignee? consignee;
                Guid customerId;

                if (item.ConsigneeCustomerId.HasValue && item.ConsigneeCustomerId.Value != Guid.Empty)
                {
                    customerId = item.ConsigneeCustomerId.Value;
                    consignee = activeConsignees.FirstOrDefault(c => c.CustomerId == customerId);
                    if (consignee is null)
                    {
                        return Result.Failure(_errorManager.ThrowBadRequest<Unit>(
                            "El consignatario indicado en la mercancía no pertenece a esta DUCA.",
                            "ERP:CONSIGNEE_NOT_IN_ORDER"));
                    }
                }
                else if (operationalOrder.BillingMode == DucaBillingMode.ByAgency)
                {
                    return Result.Failure(_errorManager.ThrowBadRequest<Unit>(
                        "Debe indicar el cliente de cada mercancía cuando la DUCA se factura por agencia.",
                        "ERP:MERCHANDISE_CONSIGNEE_REQUIRED"));
                }
                else if (fallbackCustomerId.HasValue)
                {
                    // PerClient: un solo cliente (aunque existan filas duplicadas del mismo CustomerId).
                    customerId = fallbackCustomerId.Value;
                    consignee = activeConsignees.First(c => c.CustomerId == customerId);
                }
                else
                {
                    return Result.Failure(_errorManager.ThrowBadRequest<Unit>(
                        "Debe indicar el consignatario (cliente) de cada mercancía.",
                        "ERP:MERCHANDISE_CONSIGNEE_REQUIRED"));
                }

                prepared.Add((item, consignee, customerId));
            }

            // --- Duplicados dentro del payload (misma clave del upsert) ---

            var duplicateKeys = prepared
                .GroupBy(p => BuildMerchandiseKey(
                    p.Item.MerchandiseId,
                    p.Item.MerchandisePresentationId,
                    p.CustomerId,
                    p.Item.MerchandiseDescription))
                .Where(g => g.Count() > 1)
                .Select(g => g.Key)
                .ToList();

            if (duplicateKeys.Count > 0)
            {
                return Result.Failure(_errorManager.ThrowBadRequest<Unit>(
                    "La lista contiene mercancías duplicadas.",
                    "ERP:DUPLICATE_MERCHANDISE"));
            }

            // --- Upsert ---

            foreach (var (item, consignee, customerId) in prepared)
            {
                var key = BuildMerchandiseKey(
                    item.MerchandiseId,
                    item.MerchandisePresentationId,
                    customerId,
                    item.MerchandiseDescription);

                if (existingByKey.TryGetValue(key, out var matches) && matches.Count > 0)
                {
                    var assignment = matches[0];

                    if (item.MerchandiseDescription is not null)
                    {
                        var description = item.MerchandiseDescription.Trim();
                        assignment.MerchandiseDescription = description;
                        assignment.HasMerchandiseDescription = !string.IsNullOrWhiteSpace(description);
                    }

                    if (item.Quantity.HasValue)
                        assignment.MerchandiseQuantity = item.Quantity;
                    if (item.Weight.HasValue)
                        assignment.MerchandiseWeight = item.Weight;
                    if (item.PackageCount.HasValue)
                        assignment.MerchandisePackageCount = item.PackageCount;

                    if (consignee is not null)
                        assignment.OperationalOrderConsigneeId = consignee.Id;

                    await _unitOfWork.AssignmentOperationals.UpdateAsync(assignment);
                    continue;
                }

                var newAssignment = new AssignmentOperational
                {
                    Id = Guid.NewGuid(),
                    IsActive = true,
                    OperationalOrderId = operationalOrder.Id,
                    OperationalOrderConsigneeId = consignee?.Id,
                    MerchandiseId = item.MerchandiseId,
                    MerchandisePresentationId = item.MerchandisePresentationId,
                    MerchandiseDescription = item.MerchandiseDescription?.Trim(),
                    HasMerchandiseDescription = !string.IsNullOrWhiteSpace(item.MerchandiseDescription),
                    MerchandiseQuantity = item.Quantity,
                    MerchandiseWeight = item.Weight,
                    MerchandisePackageCount = item.PackageCount,
                    Status = AssignmentOperationalStatus.None,
                    Category = MerchandiseCategory.None,
                    DestinationType = DestinationType.None,
                    AdditionalData = "{}"
                };

                await _unitOfWork.AssignmentOperationals.RegisterAssignmentOperational(newAssignment);
                existingByKey[key] = [newAssignment];
            }

            return Result.Success();
        }

        #endregion

        private static bool IsActiveAssignment(AssignmentOperational assignment)
            => assignment.IsActive && assignment.DeletedAt == null;

        private static string BuildMerchandiseKey(
            Guid? merchandiseId,
            Guid? presentationId,
            Guid customerId,
            string? description)
        {
            // Cuando hay UUID de catálogo, la descripción es un atributo a actualizar,
            // no parte de la identidad de la línea. Para registros legacy sin UUID
            // se usa la descripción para no mezclar líneas distintas.
            var hasCatalogId = merchandiseId.HasValue || presentationId.HasValue;
            var descriptionKey = hasCatalogId
                ? string.Empty
                : (description?.Trim().ToLowerInvariant() ?? string.Empty);

            return $"{merchandiseId?.ToString() ?? "-"}|{presentationId?.ToString() ?? "-"}|{customerId}|{descriptionKey}";
        }

        private static Guid GetAssignmentCustomerId(
            AssignmentOperational assignment,
            IReadOnlyDictionary<Guid, Guid> consigneeCustomerById,
            Guid? fallbackCustomerId)
        {
            if (assignment.OperationalOrderConsigneeId.HasValue
                && consigneeCustomerById.TryGetValue(assignment.OperationalOrderConsigneeId.Value, out var customerId))
            {
                return customerId;
            }

            // Asignaciones legacy sin consignatario se emparejan solo cuando la DUCA
            // tiene un único cliente efectivo.
            return fallbackCustomerId ?? Guid.Empty;
        }

        private async Task EnsureCatalogNamesAsync(
            OperationalOrder operationalOrder,
            Dictionary<Guid, string> merchandiseNames,
            Dictionary<Guid, string> presentationNames,
            CancellationToken cancellationToken)
        {
            var activeAssignments = operationalOrder.AssignmentOperationals
                .Where(IsActiveAssignment)
                .ToList();

            var missingMerchandiseIds = activeAssignments
                .Where(a => a.MerchandiseId.HasValue && !merchandiseNames.ContainsKey(a.MerchandiseId.Value))
                .Select(a => a.MerchandiseId!.Value)
                .Distinct()
                .ToList();

            if (missingMerchandiseIds.Count > 0)
            {
                var found = await _unitOfWork.Merchandises.Entities
                    .Where(m => missingMerchandiseIds.Contains(m.Id))
                    .Select(m => new { m.Id, m.Name })
                    .ToListAsync(cancellationToken);

                foreach (var merchandise in found)
                {
                    merchandiseNames[merchandise.Id] = merchandise.Name;
                }
            }

            var missingPresentationIds = activeAssignments
                .Where(a => a.MerchandisePresentationId.HasValue && !presentationNames.ContainsKey(a.MerchandisePresentationId.Value))
                .Select(a => a.MerchandisePresentationId!.Value)
                .Distinct()
                .ToList();

            if (missingPresentationIds.Count > 0)
            {
                var found = await _unitOfWork.MerchandisePresentations.Entities
                    .Where(p => missingPresentationIds.Contains(p.Id))
                    .Select(p => new { p.Id, p.Name })
                    .ToListAsync(cancellationToken);

                foreach (var presentation in found)
                {
                    presentationNames[presentation.Id] = presentation.Name;
                }
            }
        }

        #region Totales / Description

        private void ApplyTotalsDifferenceToDescription(
            OperationalOrder operationalOrder,
            IReadOnlyDictionary<Guid, string> merchandiseNames,
            IReadOnlyDictionary<Guid, string> presentationNames)
        {
            var manualDescription = StripAutoTotalsBlock(operationalOrder.Description);

            var declaredWeight = operationalOrder.TotalWeight;
            var declaredPackages = operationalOrder.TotalPackagesCount;

            // Estado final tras el upsert: cada línea activa se cuenta una sola vez.
            var activeAssignments = operationalOrder.AssignmentOperationals
                .Where(IsActiveAssignment)
                .ToList();

            var calculatedWeight = activeAssignments
                .Where(a => a.MerchandiseWeight.HasValue)
                .Sum(a => a.MerchandiseWeight!.Value);

            var calculatedPackages = activeAssignments
                .Where(a => a.MerchandisePackageCount.HasValue)
                .Sum(a => a.MerchandisePackageCount!.Value);

            var hasWeightValues = activeAssignments.Any(a => a.MerchandiseWeight.HasValue);
            var hasPackageValues = activeAssignments.Any(a => a.MerchandisePackageCount.HasValue);

            var lines = new List<string>();
            var hasDifference = false;

            if (declaredWeight.HasValue && hasWeightValues)
            {
                var diff = declaredWeight.Value - calculatedWeight;
                if (diff != 0)
                {
                    hasDifference = true;
                    lines.Add($"Peso declarado: {declaredWeight.Value:0.##} | Peso mercancías: {calculatedWeight:0.##} | Diferencia: {diff:+0.##;-0.##;0}");
                }
            }

            if (declaredPackages.HasValue && hasPackageValues)
            {
                var diff = declaredPackages.Value - calculatedPackages;
                if (diff != 0)
                {
                    hasDifference = true;
                    lines.Add($"Bultos declarados: {declaredPackages.Value:0.##} | Bultos mercancías: {calculatedPackages:0.##} | Diferencia: {diff:+0.##;-0.##;0}");
                }
            }

            if (!hasDifference)
            {
                operationalOrder.Description = string.IsNullOrWhiteSpace(manualDescription) ? null : manualDescription;
                return;
            }

            var detailLines = new List<string>();
            foreach (var a in activeAssignments)
            {
                var merchandiseLabel = ResolveName(
                    a.MerchandiseId,
                    merchandiseNames,
                    a.MerchandiseDescription);

                var presentationLabel = ResolveName(
                    a.MerchandisePresentationId,
                    presentationNames,
                    a.MerchandisePresentationId?.ToString());

                detailLines.Add($"- Mercadería: {merchandiseLabel} / Presentación: {presentationLabel} | desc: {a.MerchandiseDescription ?? "N/A"} | peso: {(a.MerchandiseWeight.HasValue ? a.MerchandiseWeight.Value.ToString("0.##") : "N/A")} | bultos: {(a.MerchandisePackageCount.HasValue ? a.MerchandisePackageCount.Value.ToString("0.##") : "N/A")}");
            }

            var sb = new StringBuilder();
            if (!string.IsNullOrWhiteSpace(manualDescription))
            {
                sb.Append(manualDescription.TrimEnd());
                sb.AppendLine();
                sb.AppendLine();
            }

            sb.AppendLine(AutoDucaTotalsMarker);
            foreach (var line in lines) sb.AppendLine(line);
            if (detailLines.Count > 0)
            {
                sb.AppendLine("Detalle:");
                foreach (var line in detailLines) sb.AppendLine(line);
            }

            operationalOrder.Description = sb.ToString().TrimEnd();
        }

        private static string ResolveName(
            Guid? id,
            IReadOnlyDictionary<Guid, string> names,
            string? fallback)
        {
            if (id.HasValue
                && names.TryGetValue(id.Value, out var name)
                && !string.IsNullOrWhiteSpace(name))
            {
                return name;
            }

            return string.IsNullOrWhiteSpace(fallback)
                ? "N/A"
                : fallback!;
        }

        private static string? StripAutoTotalsBlock(string? description)
        {
            if (string.IsNullOrWhiteSpace(description)) return description;
            var idx = description.IndexOf(AutoDucaTotalsMarker, StringComparison.Ordinal);
            if (idx < 0) return description.TrimEnd();
            var manual = description.Substring(0, idx).TrimEnd();
            return string.IsNullOrWhiteSpace(manual) ? null : manual;
        }

        #endregion

        #region Result interno

        private class Result
        {
            public bool IsSuccess { get; private set; }
            public Unit? ErrorResponse { get; private set; }

            private Result(bool isSuccess, Unit? errorResponse = null)
            {
                IsSuccess = isSuccess;
                ErrorResponse = errorResponse;
            }

            public static Result Success() => new(true);
            public static Result Failure(Unit errorResponse) => new(false, errorResponse);
        }

        #endregion
    }
}