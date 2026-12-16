using System.Text.Json;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;
using ERP.Core.Application.Commons.Utils;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Inventory;
using ERP.Core.Database.Domain.Entities.Payrolls;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;
using ERP.Core.Database.Application.Commons.Interfaces.Services;

using ERP.Core.Warehouse.Api.Application.Features.InventoryAdjustments.v1.Commands;
using ERP.Core.Warehouse.Api.Application.Features.InventoryAdjustments.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.PurchaseOrders.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.InventoryAdjustments.v1.Handlers
{
    public class ReviewInventoryAdjustmentRequestHandler(
        IUnitOfWork unitOfWork,
        IErrorManager errorManager,
        ICodeGenerator codeGenerator) : BaseValidatorHandler<ReviewInventoryAdjustmentRequestCommand, ReviewInventoryAdjustmentRequestResponse>(unitOfWork, errorManager)
    {
        public override async Task<ReviewInventoryAdjustmentRequestResponse> Handle(
            ReviewInventoryAdjustmentRequestCommand request,
            CancellationToken ct)
        {
            var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, ct);
            if (!access.IsSuccess)
                return access.ErrorResponse!;

            if (access.Role?.RoleType is not (RoleType.Administrator or RoleType.Manager))
            {
                return _errorManager.ThrowForbidden<ReviewInventoryAdjustmentRequestResponse>(
                    "No tiene permisos para evaluar solicitudes de ajuste de inventario.",
                    "ERP:FORBIDDEN");
            }

            var adjustment = await _unitOfWork.InventoryAdjustmentRequests.Entities
                .Include(adj => adj.Branch)
                .Include(adj => adj.CostCenter)
                .Include(adj => adj.ProductStock)
                    .ThenInclude(ps => ps.Product)
                .Include(adj => adj.ProductStock)
                    .ThenInclude(ps => ps.UnitMeasure)
                .Include(adj => adj.Collaborator)
                    .ThenInclude(c => c!.WorkingInformation)
                .Where(adj =>
                    adj.Id == request.AdjustmentRequestId &&
                    adj.CompanyId == request.CompanyId &&
                    adj.DeletedAt == null)
                .FirstOrDefaultAsync(ct);

            if (adjustment is null)
            {
                return _errorManager.ThrowNotFound<ReviewInventoryAdjustmentRequestResponse>(
                    "Solicitud de ajuste de inventario no encontrada.",
                    "ERP:ADJUSTMENT_REQUEST_NOT_FOUND");
            }

            if (adjustment.Status != InventoryAdjustmentStatus.PendingReview)
            {
                return _errorManager.ThrowBadRequest<ReviewInventoryAdjustmentRequestResponse>(
                    "Esta solicitud de ajuste ya fue evaluada.",
                    "ERP:ADJUSTMENT_ALREADY_REVIEWED");
            }

            var now = NicaraguaTime.Now();
            adjustment.ReviewedByUserId = request.UserId;
            adjustment.ReviewedAt = now;
            adjustment.ReviewComments = request.ReviewComments?.Trim();

            if (!request.Approve)
            {
                adjustment.Status = InventoryAdjustmentStatus.Rejected;
                await _unitOfWork.SaveChangesAsync(ct);

                return new ReviewInventoryAdjustmentRequestResponse
                {
                    InventoryAdjustmentRequestId = adjustment.Id,
                    Status = adjustment.Status
                };
            }

            // Aprobación:
            // - Sobrante: genera una Entrada de Inventario en estado PendingReview (pasa a Entradas pendientes;
            //   el Kardex Ajuste Entrada y actualización de stock al último costo promedio ponderado se aplican al registrar la entrada).
            // - Faltante: genera Salida de Inventario + Kardex Ajuste Salida + actualización de stock + deducción opcional.
            var stock = adjustment.ProductStock;
            var currentQty = Math.Round(stock.AvailableQuantity, 3, MidpointRounding.AwayFromZero);

            var latestKardex = await _unitOfWork.Kardex.Entities
                .AsNoTracking()
                .Where(k =>
                    k.DeletedAt == null &&
                    k.ProductId == adjustment.ProductId &&
                    k.CostCenterId == adjustment.CostCenterId)
                .OrderByDescending(k => k.CreatedAt)
                .ThenByDescending(k => k.TransactionDate)
                .ThenByDescending(k => k.TransactionTime)
                .Select(k => new { k.AverageCost, k.UnitCost })
                .FirstOrDefaultAsync(ct);

            var resolvedCost = latestKardex is { AverageCost: > 0m }
                ? latestKardex.AverageCost
                : latestKardex is { UnitCost: > 0m }
                    ? latestKardex.UnitCost
                    : (stock.WeightedAverageCost > 0m ? stock.WeightedAverageCost : adjustment.UnitCost);

            var unitCost = Math.Round(resolvedCost, 2, MidpointRounding.AwayFromZero);
            var qty = Math.Round(adjustment.AdjustmentQuantity, 3, MidpointRounding.AwayFromZero);
            var movementValue = Math.Round(qty * unitCost, 2, MidpointRounding.AwayFromZero);

            var branchCode = (adjustment.Branch?.BranchCode ?? "GEN").Trim().ToUpperInvariant();
            var kardexType = stock.Product?.ProductUsageType == ProductUsageType.Administrative
                ? KardexType.Administrative
                : KardexType.Operational;

            Guid? createdEntryId = null;
            Guid? createdOutputId = null;

            if (adjustment.IsSurplus)
            {
                var (isCodeGenerated, generatedEntryCode) =
                    await codeGenerator.GenerateCodeToInventoryPendingInputs(branchCode, ct);

                if (!isCodeGenerated || string.IsNullOrWhiteSpace(generatedEntryCode))
                {
                    return _errorManager.ThrowBadRequest<ReviewInventoryAdjustmentRequestResponse>(
                        "Ocurrió un error al generar el código para la entrada de inventario.",
                        "ERP:01");
                }

                var additionalData = new PurchaseOrderEntryAdditionalData
                {
                    ProcessedByUserId = adjustment.RequestedByUserId,
                    Items =
                    [
                        new PurchaseOrderEntryAdditionalItem
                        {
                            ProductId = adjustment.ProductId,
                            ProductName = stock.Product?.ProductName,
                            ProductCode = stock.Product?.Code,
                            Quantity = qty,
                            UnitPrice = unitCost,
                            OriginalCurrency = Currency.NIO,
                            OriginalUnitPrice = unitCost,
                            UnitMeasureId = stock.UnitMeasureId,
                            UnitMeasureName = stock.UnitMeasure?.Name,
                            UnitMeasureSymbol = stock.UnitMeasure?.Symbol,
                            CostCenterId = adjustment.CostCenterId,
                            CostCenterName = adjustment.CostCenter?.CostCenterName,
                            CostCenterCode = adjustment.CostCenter?.CostCenterCode,
                            CostCenterDescription = adjustment.CostCenter?.Description,
                            CostCenterCoilCode = adjustment.CostCenter?.CoilCode
                        }
                    ]
                };

                var entry = new InventoryEntry
                {
                    Id = Guid.NewGuid(),
                    Code = generatedEntryCode.ToUpperInvariant(),
                    EntryType = EntryType.InventoryAdjustment,
                    EntryStatus = EntryStatus.PendingReview,
                    Observations = $"Ajuste de inventario ({adjustment.Code}): {adjustment.Justification}",
                    WorkAreaId = adjustment.WorkAreaId,
                    BranchId = adjustment.BranchId,
                    AdditionalData = JsonSerializer.Serialize(additionalData, JsonManager.SnakeCaseOptions)
                };

                await _unitOfWork.InventoryEntries.RegisterInventoryEntry(entry);
                createdEntryId = entry.Id;

                adjustment.Status = InventoryAdjustmentStatus.Approved;
                adjustment.InventoryEntryId = createdEntryId;

                await _unitOfWork.SaveChangesAsync(ct);

                return new ReviewInventoryAdjustmentRequestResponse
                {
                    InventoryAdjustmentRequestId = adjustment.Id,
                    Status = adjustment.Status,
                    InventoryEntryId = createdEntryId
                };
            }

            if (currentQty < qty)
            {
                return _errorManager.ThrowBadRequest<ReviewInventoryAdjustmentRequestResponse>(
                    $"Stock insuficiente para aplicar la salida por ajuste. Disponible actual: {currentQty}, ajuste requerido: {qty}.",
                    "ERP:INSUFFICIENT_STOCK");
            }

            var newQty = Math.Round(currentQty - qty, 3, MidpointRounding.AwayFromZero);

            var removalReasonId = await _unitOfWork.ReasonsInventoryRemoval.Entities
                .AsNoTracking()
                .Where(r => r.DeletedAt == null && r.IsActive)
                .OrderBy(r => r.CreatedAt)
                .Select(r => (Guid?)r.Id)
                .FirstOrDefaultAsync(ct);

            if (!removalReasonId.HasValue)
            {
                return _errorManager.ThrowBadRequest<ReviewInventoryAdjustmentRequestResponse>(
                    "No existe un motivo de salida de inventario activo configurado para generar la salida por ajuste.",
                    "ERP:MISSING_REMOVAL_REASON");
            }

            var outputCount = await _unitOfWork.InventoryOutputs.Entities
                .AsNoTracking()
                .Where(o => o.BranchId == adjustment.BranchId)
                .CountAsync(ct);

            var output = new Database.Domain.Entities.Inventory.InventoryOutputs
            {
                Id = Guid.NewGuid(),
                Code = $"SAL-AJ-{branchCode}-{(outputCount + 1):D4}",
                Status = InventoryOutputsStatus.Dispatched,
                Observations = $"Ajuste de inventario ({adjustment.Code}): {adjustment.Justification}",
                BranchId = adjustment.BranchId,
                WorkAreaId = adjustment.WorkAreaId,
                CostCenterId = adjustment.CostCenterId,
                ReasonsInventoryRemovalId = removalReasonId.Value,
                DispatchedByUserId = request.UserId,
                DispatchedAt = now,
                DispatchedJustification = adjustment.Justification
            };

            await _unitOfWork.InventoryOutputs.RegisterInventoryOutput(output);
            createdOutputId = output.Id;

            stock.AvailableQuantity = newQty;
            stock.Status = newQty <= 0m
                ? ProductStockStatus.Empty
                : newQty <= stock.MinimumStock
                    ? ProductStockStatus.LowBalance
                    : ProductStockStatus.Stable;

            var newTotalKardex = Math.Round(newQty * unitCost, 2, MidpointRounding.AwayFromZero);

            var kardex = new Kardex
            {
                Id = Guid.NewGuid(),
                KardexType = kardexType,
                ReferenceType = ReferenceType.None,
                MovementType = KardexMovementType.AdjustmentExit,
                Units = qty,
                UnitCost = unitCost,
                TotalInput = 0m,
                TotalOutput = movementValue,
                TotalUnits = newQty,
                AverageCost = unitCost,
                TotalKardex = newTotalKardex,
                TransactionDate = DateOnly.FromDateTime(now),
                TransactionTime = TimeOnly.FromDateTime(now),
                ProductId = adjustment.ProductId,
                MovementByUserId = request.UserId,
                WorkAreaId = adjustment.WorkAreaId,
                CostCenterId = adjustment.CostCenterId,
                InventoryEntryId = createdEntryId,
                InventoryOutputId = createdOutputId
            };

            await _unitOfWork.Kardex.RegisterKardexMovement(kardex);

            // Si es por Daño y Gerencia autoriza el cobro vía deducción a nómina
            Guid? createdDeductionId = null;
            var applyDeduction = adjustment.Reason == InventoryAdjustmentReason.Damage &&
                                 (request.ApplyPayrollDeduction ?? adjustment.ApplyPayrollDeduction);

            adjustment.ApplyPayrollDeduction = applyDeduction;

            if (applyDeduction && adjustment.Collaborator is not null)
            {
                var numberFortnights = request.NumberFortnights ?? adjustment.NumberFortnights ?? 1;
                if (numberFortnights < 1) numberFortnights = 1;

                var deductionAmount = Math.Round(
                    request.DeductionAmount ?? adjustment.DeductionAmount ?? movementValue,
                    2,
                    MidpointRounding.AwayFromZero);

                if (deductionAmount > 0m)
                {
                    var exchangeRate = await _unitOfWork.ValidityDeductions.Entities
                        .AsNoTracking()
                        .Where(val => val.Status && val.EndDate == null && val.Type == TaxType.ExchangeRate)
                        .Select(val => (decimal?)val.Value)
                        .FirstOrDefaultAsync(ct);

                    if (exchangeRate is null or <= 0m)
                    {
                        return _errorManager.ThrowBadRequest<ReviewInventoryAdjustmentRequestResponse>(
                            "No se encontró un tipo de cambio activo en la configuración para registrar la deducción a nómina.",
                            "ERP:EXCHANGE_RATE_NOT_FOUND");
                    }

                    var rate = exchangeRate.Value;
                    var fortnightlyAmount = Math.Round(deductionAmount / numberFortnights, 2, MidpointRounding.AwayFromZero);
                    var fortnightlyAmountUsd = Math.Round(fortnightlyAmount / rate, 2, MidpointRounding.AwayFromZero);
                    var totalAmountUsd = Math.Round(deductionAmount / rate, 2, MidpointRounding.AwayFromZero);

                    var deductionId = Guid.NewGuid();
                    var description = $"Cargo por daño en inventario ({adjustment.Code} - {stock.Product?.ProductName}): {adjustment.ChargeJustification ?? adjustment.Justification}";

                    var collaboratorBranchId = adjustment.Collaborator.WorkingInformation?.BranchId ?? adjustment.BranchId;

                    var activePayroll = await _unitOfWork.Payrolls.Entities
                        .Where(p =>
                            p.Status == PayrollStatus.Progress &&
                            p.PayrollType == PayrollType.Ordinary &&
                            p.BranchId == collaboratorBranchId)
                        .OrderByDescending(p => p.CreatedAt)
                        .FirstOrDefaultAsync(ct);

                    OrdinaryPayroll? ordinaryPayroll = null;
                    if (activePayroll is not null)
                    {
                        ordinaryPayroll = await _unitOfWork.OrdinaryPayrolls.Entities
                            .Where(op => op.PayrollId == activePayroll.Id && op.CollaboratorId == adjustment.Collaborator.Id)
                            .FirstOrDefaultAsync(ct);
                    }

                    var deduction = new Deduction
                    {
                        Id = deductionId,
                        Currency = Currency.NIO,
                        Type = DeductionType.OtherDeductions,
                        Status = ordinaryPayroll is not null ? DeductionStatus.Progress : DeductionStatus.Pending,
                        Description = description.Length > 500 ? description[..500] : description,
                        CollaboratorId = adjustment.Collaborator.Id,
                        FortnightlyAmount = fortnightlyAmount,
                        FortnightlyAmountInDollars = fortnightlyAmountUsd,
                        AmountPaid = 0m,
                        AmountPaidInDollars = 0m,
                        TotalBalance = deductionAmount,
                        TotalBalanceInDollars = totalAmountUsd,
                        NumberFortnights = numberFortnights,
                        NumberFortnightsPaid = 0,
                        TotalAmount = deductionAmount,
                        TotalAmountInDollars = totalAmountUsd
                    };

                    await _unitOfWork.Deductions.RegisterDeduction(deduction);

                    if (activePayroll is not null && ordinaryPayroll is not null)
                    {
                        var deductionsData = string.IsNullOrWhiteSpace(ordinaryPayroll.DeductionsAdditionalData)
                            ? new DeductionsAdditionalData()
                            : JsonSerializer.Deserialize<DeductionsAdditionalData>(ordinaryPayroll.DeductionsAdditionalData)
                              ?? new DeductionsAdditionalData();

                        deductionsData.OtherDeductions = Math.Round(
                            deductionsData.OtherDeductions + fortnightlyAmount,
                            2,
                            MidpointRounding.AwayFromZero);

                        var totalAdditionalDeductions =
                            deductionsData.Loans +
                            deductionsData.Purisima +
                            deductionsData.ChildSupportGarnishment +
                            deductionsData.SalaryAdvance +
                            deductionsData.JudicialSeizures +
                            deductionsData.UniformDeduction +
                            deductionsData.CashShortage +
                            deductionsData.OtherDeductions +
                            deductionsData.DeductionForLossesBulk +
                            deductionsData.Absences +
                            deductionsData.LateArrivals;

                        ordinaryPayroll.TotalDeducctions = ordinaryPayroll.TotalLegalDeductions + totalAdditionalDeductions;
                        ordinaryPayroll.TotalToPay = ordinaryPayroll.TotalIncome - ordinaryPayroll.TotalLegalDeductions - totalAdditionalDeductions + ordinaryPayroll.TotalTravelExpenses;
                        ordinaryPayroll.DeductionsAdditionalData = JsonSerializer.Serialize(deductionsData);

                        await _unitOfWork.DeductionPaymentHistories.RegisterDeductionPaymentHistory(new DeductionPaymentHistory
                        {
                            Currency = Currency.NIO,
                            Status = DeductionPaymentStatus.Pending,
                            Origin = SourceDeductionPayment.Payroll,
                            PayrollId = activePayroll.Id,
                            DeductionId = deductionId,
                            AmountPaid = fortnightlyAmount,
                            AmountPaidInDollars = fortnightlyAmountUsd,
                            PaymentDate = now
                        });
                    }

                    adjustment.NumberFortnights = numberFortnights;
                    adjustment.DeductionAmount = deductionAmount;
                    adjustment.DeductionId = deductionId;
                    createdDeductionId = deductionId;
                }
            }

            adjustment.Status = InventoryAdjustmentStatus.Approved;
            adjustment.InventoryEntryId = createdEntryId;
            adjustment.InventoryOutputId = createdOutputId;
            adjustment.KardexId = kardex.Id;

            await _unitOfWork.SaveChangesAsync(ct);

            return new ReviewInventoryAdjustmentRequestResponse
            {
                InventoryAdjustmentRequestId = adjustment.Id,
                Status = adjustment.Status,
                InventoryEntryId = createdEntryId,
                InventoryOutputId = createdOutputId,
                KardexId = kardex.Id,
                DeductionId = createdDeductionId
            };
        }
    }
}
