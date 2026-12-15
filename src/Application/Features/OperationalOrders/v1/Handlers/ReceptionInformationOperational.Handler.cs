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

            #region Crear asignaciones operacionales

            if (touchesMerchandises)
            {
                var createResult = await CreateMerchandisesAsync(
                    operationalOrder,
                    validMerchandises,
                    access.User.Id,
                    cancellationToken);

                if (!createResult.IsSuccess)
                {
                    return (Unit)createResult.ErrorResponse!;
                }

                operationalOrder.HasAssignmentOperationalActive = true;
                operationalOrder.Status = OperationalOrderStatus.Assignment;
            }

            #endregion

            #region Totales DUCA vs mercancías (Description)

            if (touchesTotals || touchesMerchandises || request.Description is not null)
            {
                ApplyTotalsDifferenceToDescription(operationalOrder, validMerchandises);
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
            var requestedCustomerIds = (request.Consignees ?? [])
                .Where(c => c.CustomerId != Guid.Empty)
                .Select(c => c.CustomerId)
                .Distinct()
                .ToList();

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

            var activeConsignees = operationalOrder.Consignees
                .Where(c => c.DeletedAt == null)
                .ToList();

            // En ByAgency no se fuerza AgencyId; la agencia puede ser cliente en mercancías.
            if (operationalOrder.BillingMode == DucaBillingMode.ByAgency)
            {
                // Sin restricción de IsAgency. La validación fuerte es por mercancía (al agregar mercancías).
                return Result.Success();
            }

            // PerClient: estado final efectivo debe quedar con exactamente 1 consignatario activo.
            var shouldValidatePerClient = operationalOrder.BillingMode == DucaBillingMode.PerClient
                && (touchesBillingMode || touchesConsignees || touchesMerchandises || touchesAgency);

            if (shouldValidatePerClient)
            {
                if (activeConsignees.Count != 1)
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

        private async Task<Result> CreateMerchandisesAsync(
            OperationalOrder operationalOrder,
            List<MerchandiseCreate> incoming,
            Guid userId,
            CancellationToken cancellationToken)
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
                    .ToListAsync(cancellationToken);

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

            Dictionary<Guid, Guid> presentationToMerchandise = new();
            if (presentationIds.Count > 0)
            {
                var existingPresentations = await _unitOfWork.MerchandisePresentations.Entities
                    .Where(p => presentationIds.Contains(p.Id))
                    .Select(p => new { p.Id, p.MerchandiseId })
                    .ToListAsync(cancellationToken);

                var missing = presentationIds.Except(existingPresentations.Select(p => p.Id)).ToList();
                if (missing.Count > 0)
                {
                    return Result.Failure(_errorManager.ThrowNotFound<Unit>(
                        "Una o más presentaciones de mercadería no existen en el catálogo.",
                        "ERP:MERCHANDISE_PRESENTATION_NOT_FOUND"));
                }

                presentationToMerchandise = existingPresentations.ToDictionary(p => p.Id, p => p.MerchandiseId);

                foreach (var item in incoming.Where(i => i.MerchandisePresentationId.HasValue))
                {
                    var merchandiseId = presentationToMerchandise[item.MerchandisePresentationId!.Value];
                    if (item.MerchandiseId.HasValue && item.MerchandiseId.Value != merchandiseId)
                    {
                        return Result.Failure(_errorManager.ThrowBadRequest<Unit>(
                            "La presentación de mercadería no pertenece a la mercadería indicada.",
                            "ERP:MERCHANDISE_PRESENTATION_MISMATCH"));
                    }

                    item.MerchandiseId ??= merchandiseId;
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

            // --- Consignatarios (estado efectivo) ---

            var activeConsignees = operationalOrder.Consignees
                .Where(c => c.DeletedAt == null)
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
                    operationalOrder.Consignees.Add(consignee);
                    activeConsignees.Add(consignee);
                }
            }

            if (operationalOrder.BillingMode == DucaBillingMode.PerClient && activeConsignees.Count != 1)
            {
                return Result.Failure(_errorManager.ThrowBadRequest<Unit>(
                    "En modo por cliente debe existir exactamente un consignatario activo en la DUCA.",
                    "ERP:PER_CLIENT_SINGLE_CONSIGNEE_REQUIRED"));
            }

            // --- Create ---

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
                else if (operationalOrder.BillingMode == DucaBillingMode.ByAgency)
                {
                    return Result.Failure(_errorManager.ThrowBadRequest<Unit>(
                        "Debe indicar el cliente de cada mercancía cuando la DUCA se factura por agencia.",
                        "ERP:MERCHANDISE_CONSIGNEE_REQUIRED"));
                }
                else if (activeConsignees.Count == 1)
                {
                    // PerClient (o único consignatario): se asocia automáticamente.
                    consignee = activeConsignees[0];
                }
                else
                {
                    return Result.Failure(_errorManager.ThrowBadRequest<Unit>(
                        "Debe indicar el consignatario (cliente) de cada mercancía.",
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

        #region Totales / Description

        private void ApplyTotalsDifferenceToDescription(OperationalOrder operationalOrder, List<MerchandiseCreate> incomingMerchandises)
        {
            var manualDescription = StripAutoTotalsBlock(operationalOrder.Description);

            var declaredWeight = operationalOrder.TotalWeight;
            var declaredPackages = operationalOrder.TotalPackagesCount;

            var existingActive = operationalOrder.AssignmentOperationals
                .Where(a => a.IsActive)
                .ToList();

            var existingWeight = existingActive.Where(a => a.MerchandiseWeight.HasValue).Sum(a => a.MerchandiseWeight!.Value);
            var existingPackages = existingActive.Where(a => a.MerchandisePackageCount.HasValue).Sum(a => a.MerchandisePackageCount!.Value);

            var incomingWeight = incomingMerchandises.Where(m => m.Weight.HasValue).Sum(m => m.Weight!.Value);
            var incomingPackages = incomingMerchandises.Where(m => m.PackageCount.HasValue).Sum(m => m.PackageCount!.Value);

            var hasWeightValues = existingActive.Any(a => a.MerchandiseWeight.HasValue) || incomingMerchandises.Any(m => m.Weight.HasValue);
            var hasPackageValues = existingActive.Any(a => a.MerchandisePackageCount.HasValue) || incomingMerchandises.Any(m => m.PackageCount.HasValue);

            var calculatedWeight = existingWeight + incomingWeight;
            var calculatedPackages = existingPackages + incomingPackages;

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
            foreach (var a in existingActive)
            {
                detailLines.Add($"- Mercadería: {a.MerchandiseId?.ToString() ?? "N/A"} / Presentación: {a.MerchandisePresentationId?.ToString() ?? "N/A"} | desc: {a.MerchandiseDescription ?? "N/A"} | peso: {(a.MerchandiseWeight.HasValue ? a.MerchandiseWeight.Value.ToString("0.##") : "N/A")} | bultos: {(a.MerchandisePackageCount.HasValue ? a.MerchandisePackageCount.Value.ToString("0.##") : "N/A")}");
            }
            foreach (var m in incomingMerchandises)
            {
                detailLines.Add($"- Mercadería: {m.MerchandiseId?.ToString() ?? "N/A"} / Presentación: {m.MerchandisePresentationId?.ToString() ?? "N/A"} | desc: {m.MerchandiseDescription ?? "N/A"} | peso: {(m.Weight.HasValue ? m.Weight.Value.ToString("0.##") : "N/A")} | bultos: {(m.PackageCount.HasValue ? m.PackageCount.Value.ToString("0.##") : "N/A")}");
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
