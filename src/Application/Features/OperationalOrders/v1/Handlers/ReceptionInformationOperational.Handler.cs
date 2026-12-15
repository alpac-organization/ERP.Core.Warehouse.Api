using MediatR;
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
                .Where(po => po.Id == request.OperationalOrderId)
                .FirstOrDefaultAsync(cancellationToken);

            if (operationalOrder is null)
            {
                return _errorManager.ThrowNotFound<Unit>(
                    $"Operational order with ID {request.OperationalOrderId} not found.",
                    "ERP:01");
            }

            #endregion

            #region Consignatarios / cliente (flujo DUCA multi-cliente)

            var consigneeResult = await SyncConsigneesAsync(operationalOrder, request, cancellationToken);
            if (!consigneeResult.IsSuccess)
            {
                return (Unit)consigneeResult.ErrorResponse!;
            }

            #endregion

            #region Campos escalares de la orden

            operationalOrder.TotalWeight = request.MerchandiseWeight ?? operationalOrder.TotalWeight;
            operationalOrder.TotalPackagesCount = request.PackageAmount ?? operationalOrder.TotalPackagesCount;
            operationalOrder.ShippingCompany = request.ShippingCompany ?? operationalOrder.ShippingCompany;
            operationalOrder.Sender = request.Sender ?? operationalOrder.Sender;
            operationalOrder.Description = request.Description ?? operationalOrder.Description;
            // HasConsignees ya no existe en la entidad; se deriva de Consignees.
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

            #region Crear asignaciones operacionales

            // Se pueden agregar mercancías en cualquier PATCH.
            // Cada llamada con items agrega nuevas AssignmentOperational.

            var validMerchandises = (request.Merchandises ?? [])
                .Where(m => m.MerchandiseId.HasValue
                            || m.MerchandisePresentationId.HasValue
                            || !string.IsNullOrWhiteSpace(m.MerchandiseDescription))
                .ToList();

            if (validMerchandises.Count > 0)
            {
                var createResult = await CreateMerchandisesAsync(
                    operationalOrder,
                    validMerchandises,
                    access.User.Id);

                if (!createResult.IsSuccess)
                {
                    return (Unit)createResult.ErrorResponse!;
                }

                operationalOrder.HasAssignmentOperationalActive = true;
                operationalOrder.Status = OperationalOrderStatus.Assignment;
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
            CancellationToken cancellationToken)
        {
            var requestedCustomerIds = (request.Consignees ?? [])
                .Where(c => c.CustomerId != Guid.Empty)
                .Select(c => c.CustomerId)
                .Distinct()
                .ToList();

            var hasExistingConsignees = operationalOrder.Consignees.Any(c => c.DeletedAt == null);
            var hasAnyCustomerSource = requestedCustomerIds.Count > 0 || hasExistingConsignees;

            if (!hasAnyCustomerSource)
            {
                return Result.Failure(_errorManager.ThrowBadRequest<Unit>(
                    "Debe asignar al menos un cliente/consignatario a la orden operacional.",
                    "ERP:CUSTOMER_REQUIRED"));
            }

            if (requestedCustomerIds.Count > 0)
            {
                var existingCustomers = await _unitOfWork.Customers.Entities
                    .Where(c => c.IsActive && requestedCustomerIds.Contains(c.Id))
                    .Select(c => new { c.Id, c.IsAgency })
                    .ToListAsync(cancellationToken);

                var missing = requestedCustomerIds.Except(existingCustomers.Select(c => c.Id)).ToList();
                if (missing.Count > 0)
                {
                    return Result.Failure(_errorManager.ThrowNotFound<Unit>(
                        "Uno o más clientes seleccionados no existen en nuestros registros.",
                        "ERP:CUSTOMER_NOT_FOUND"));
                }

                foreach (var customerId in requestedCustomerIds)
                {
                    if (operationalOrder.Consignees.Any(c => c.CustomerId == customerId && c.DeletedAt == null))
                        continue;

                    var consignee = new OperationalOrderConsignee
                    {
                        Id = Guid.NewGuid(),
                        OperationalOrderId = operationalOrder.Id,
                        CustomerId = customerId
                    };

                    await _unitOfWork.OperationalOrderConsignees.RegisterConsignee(consignee);
                    operationalOrder.Consignees.Add(consignee);
                }
            }

            // Agencia (operativa): solo relevante cuando la facturación es por cliente.
            if (request.AgencyId.HasValue)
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

            if (request.BillingMode.HasValue)
                operationalOrder.BillingMode = request.BillingMode.Value;

            var activeConsignees = operationalOrder.Consignees
                .Where(c => c.DeletedAt == null)
                .ToList();

            // Validación modo por agencia: exactamente un consignatario con Customer.IsAgency = true.
            if (operationalOrder.BillingMode == DucaBillingMode.ByAgency)
            {
                var agencyCustomerIds = await _unitOfWork.Customers.Entities
                    .Where(c => activeConsignees.Select(ac => ac.CustomerId).Contains(c.Id) && c.IsAgency)
                    .Select(c => c.Id)
                    .ToListAsync(cancellationToken);

                var agencyConsignees = activeConsignees
                    .Where(c => agencyCustomerIds.Contains(c.CustomerId))
                    .ToList();

                if (agencyConsignees.Count != 1)
                {
                    return Result.Failure(_errorManager.ThrowBadRequest<Unit>(
                        "En modo por agencia debe existir exactamente un consignatario con IsAgency = true.",
                        "ERP:AGENCY_CONSIGNEE_REQUIRED"));
                }

                // En modo por agencia no se usa AgencyId (la agencia se representa como consignatario).
                operationalOrder.AgencyId = null;
            }
            else
            {
                // PerClient: AgencyId opcional (quién trajo la carga).
            }

            // HasConsignees ya no existe en la entidad; se deriva de Consignees.

            return Result.Success();
        }

        #endregion

        #region Crear mercancías

        private async Task<Result> CreateMerchandisesAsync(
            OperationalOrder operationalOrder,
            List<MerchandiseCreate> incoming,
            Guid userId)
        {
            // --- Validaciones de catálogo ---

            var merchandiseIds = incoming
                .Where(m => m.MerchandiseId.HasValue)
                .Select(m => m.MerchandiseId!.Value)
                .Distinct()
                .ToList();

            if (merchandiseIds.Count > 0)
            {
                var existingMerchandiseIds = await _unitOfWork.Merchandises.Entities
                    .Where(m => merchandiseIds.Contains(m.Id))
                    .Select(m => m.Id)
                    .ToListAsync();

                var missing = merchandiseIds.Except(existingMerchandiseIds).ToList();
                if (missing.Count > 0)
                {
                    return Result.Failure(_errorManager.ThrowNotFound<Unit>(
                        "Una o más mercaderías seleccionadas no existen en el catálogo.",
                        "ERP:MERCHANDISE_NOT_FOUND"));
                }
            }

            var presentationIds = incoming
                .Where(m => m.MerchandisePresentationId.HasValue)
                .Select(m => m.MerchandisePresentationId!.Value)
                .Distinct()
                .ToList();

            if (presentationIds.Count > 0)
            {
                var existingPresentations = await _unitOfWork.MerchandisePresentations.Entities
                    .Where(p => presentationIds.Contains(p.Id))
                    .Select(p => new { p.Id, p.MerchandiseId })
                    .ToListAsync();

                var missing = presentationIds.Except(existingPresentations.Select(p => p.Id)).ToList();
                if (missing.Count > 0)
                {
                    return Result.Failure(_errorManager.ThrowNotFound<Unit>(
                        "Una o más presentaciones de mercadería no existen en el catálogo.",
                        "ERP:MERCHANDISE_PRESENTATION_NOT_FOUND"));
                }

                foreach (var item in incoming.Where(i => i.MerchandisePresentationId.HasValue))
                {
                    var presentation = existingPresentations.First(p => p.Id == item.MerchandisePresentationId!.Value);
                    if (item.MerchandiseId.HasValue && item.MerchandiseId.Value != presentation.MerchandiseId)
                    {
                        return Result.Failure(_errorManager.ThrowBadRequest<Unit>(
                            "La presentación de mercadería no pertenece a la mercadería indicada.",
                            "ERP:MERCHANDISE_PRESENTATION_MISMATCH"));
                    }

                    item.MerchandiseId ??= presentation.MerchandiseId;
                }
            }

            // --- Duplicados entre items ---

            var duplicateIds = incoming
                .Where(m => m.MerchandiseId.HasValue)
                .GroupBy(m => new { m.MerchandiseId, m.MerchandisePresentationId, Description = m.MerchandiseDescription?.Trim().ToLower() })
                .Where(g => g.Count() > 1)
                .Select(g => g.Key.MerchandiseId!.Value)
                .Distinct()
                .ToList();

            if (duplicateIds.Count > 0)
            {
                return Result.Failure(_errorManager.ThrowBadRequest<Unit>(
                    "La lista contiene mercancías duplicadas.",
                    "ERP:DUPLICATE_MERCHANDISE"));
            }

            // --- Create ---

            var activeConsignees = operationalOrder.Consignees
                .Where(c => c.DeletedAt == null)
                .ToList();

            foreach (var item in incoming)
            {
                OperationalOrderConsignee? consignee = null;

                if (item.ConsigneeCustomerId.HasValue && item.ConsigneeCustomerId.Value != Guid.Empty)
                {
                    consignee = activeConsignees.FirstOrDefault(c => c.CustomerId == item.ConsigneeCustomerId.Value);
                    if (consignee is null)
                    {
                        return Result.Failure(_errorManager.ThrowBadRequest<Unit>(
                            "El consignatario indicado en la mercancía no pertenece a esta DUCA.",
                            "ERP:CONSIGNEE_NOT_IN_ORDER"));
                    }
                }
                else if (activeConsignees.Count == 1)
                {
                    // Caso actual: 1 DUCA = 1 cliente, se asocia automáticamente.
                    consignee = activeConsignees[0];
                }
                else if (activeConsignees.Count > 1)
                {
                    return Result.Failure(_errorManager.ThrowBadRequest<Unit>(
                        "Debe indicar el consignatario (cliente) de cada mercancía cuando la DUCA tiene varios clientes.",
                        "ERP:MERCHANDISE_CONSIGNEE_REQUIRED"));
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
            }

            return Result.Success();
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