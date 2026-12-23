using System.Text.Json;
using MediatR;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Utils;
using ERP.Core.Application.Commons.Interfaces;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Inventory;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Services;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Features.InventoryReturns.v1.Commands;
using ERP.Core.Warehouse.Api.Application.Features.PurchaseOrders.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.InventoryReturns.v1.Handlers;

public class ResolveInventoryReturnHandler(
    IUnitOfWork unitOfWork,
    IErrorManager errorManager,
    ICodeGenerator codeGenerator)
    : BaseValidatorHandler<ResolveInventoryReturnCommand, Unit>(unitOfWork, errorManager)
{
    public override async Task<Unit> Handle(ResolveInventoryReturnCommand request, CancellationToken ct)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode, ct);
        if (!access.IsSuccess) return access.ErrorResponse;

        if (access.Role?.RoleType is not (RoleType.Administrator or RoleType.Supervisor))
            return _errorManager.ThrowUnauthorized<Unit>(
                "No tiene permisos para resolver y cerrar devoluciones.",
                "ERP:INVALID_ACCESS");

        var entity = await _unitOfWork.InventoryReturns.Entities
            .Include(r => r.InventoryOutputRequest)
                .ThenInclude(req => req.InventoryOutput)
            .Include(r => r.Branch)
            .Include(r => r.CostCenter)
            .Include(r => r.ApprovedByUser)
            .Include(r => r.Items)
                .ThenInclude(i => i.ProductStock)
                    .ThenInclude(ps => ps.Product)
            .Include(r => r.Items)
                .ThenInclude(i => i.ProductStock)
                    .ThenInclude(ps => ps.UnitMeasure)
            .Where(r =>
                r.Id == request.InventoryReturnId &&
                r.DeletedAt == null &&
                r.Branch.CompanyId == request.CompanyId)
            .FirstOrDefaultAsync(ct);

        if (entity is null)
            return _errorManager.ThrowNotFound<Unit>(
                "La devolución de inventario no fue encontrada.",
                "ERP:INVENTORY_RETURN_NOT_FOUND");

        if (entity.Status is not (InventoryReturnStatus.InTransit or InventoryReturnStatus.UnderSupplierClaim))
            return _errorManager.ThrowBadRequest<Unit>(
                "La devolución debe estar recibida en bodega (En tránsito o En reclamo) para resolverse.",
                "ERP:INVENTORY_RETURN_INVALID_STATUS");

        if (request.RejectEntry)
        {
            if (string.IsNullOrWhiteSpace(request.RejectionReason))
                return _errorManager.ThrowBadRequest<Unit>(
                    "Debe indicar el motivo del rechazo de entrada en inventario.",
                    "ERP:INVENTORY_RETURN_REJECTION_REASON_REQUIRED");

            entity.Status = InventoryReturnStatus.Rejected;
            entity.RejectionReason = request.RejectionReason.Trim();
            entity.ResolvedByUserId = request.UserId;
            entity.ResolvedAt = DateTime.UtcNow;

            await _unitOfWork.InventoryReturns.UpdateAsync(entity);
            await _unitOfWork.SaveChangesAsync(ct);

            return Unit.Value;
        }

        if (request.ResolutionType == InventoryReturnResolutionType.SupplierCreditNoteOrCash &&
            string.IsNullOrWhiteSpace(request.CreditNoteOrReceiptNumber))
            return _errorManager.ThrowBadRequest<Unit>(
                "Debe ingresar el número de Nota de Crédito o comprobante de efectivo.",
                "ERP:INVENTORY_RETURN_CREDIT_NOTE_REQUIRED");

        var nowUtc = DateTime.UtcNow;
        var localNow = NicaraguaTime.Now();
        var activeItems = entity.Items.Where(i => i.DeletedAt == null && i.ReturnedQuantity > 0).ToList();

        if (activeItems.Count == 0)
            return _errorManager.ThrowBadRequest<Unit>(
                "La devolución no tiene ítems activos para procesar.",
                "ERP:INVENTORY_RETURN_NO_ITEMS");

        var branchCode = (entity.Branch?.BranchCode ?? string.Empty).ToUpperInvariant();
        var (isCodeGenerated, generatedEntryCode) =
            await codeGenerator.GenerateCodeToInventoryPendingInputs(branchCode, ct);

        if (!isCodeGenerated || string.IsNullOrWhiteSpace(generatedEntryCode))
            return _errorManager.ThrowBadRequest<Unit>(
                "Ocurrió un error al generar el código para la entrada de inventario.",
                "ERP:01");

        var restoresAvailableStock = request.ResolutionType is
            InventoryReturnResolutionType.ReturnToStock or
            InventoryReturnResolutionType.SupplierPhysicalReplacement;

        var entryAdditionalData = new PurchaseOrderEntryAdditionalData
        {
            PurchaseOrderId = null,
            ProcessedByUserId = entity.ApprovedByUserId ?? request.UserId,
            ProcessedByUserName = entity.ApprovedByUser?.Fullname ?? access.User.Fullname,
            EvidenceImages = ExtractEvidenceImages(entity.AdditionalData),
            Items = []
        };

        // Siempre se registra la entrada al inventario con el código estándar de entradas y sus ítems.
        var inventoryEntry = new InventoryEntry
        {
            Id = Guid.NewGuid(),
            Code = generatedEntryCode.ToUpperInvariant(),
            Observations = string.IsNullOrWhiteSpace(request.ResolutionNotes)
                ? $"Entrada por devolución {entity.Code}"
                : $"Entrada por devolución {entity.Code} - {request.ResolutionNotes.Trim()}",
            EntryType = EntryType.Return,
            EntryStatus = EntryStatus.ApprovedEntry,
            WorkAreaId = entity.WorkAreaId,
            BranchId = entity.BranchId,
            PurchaseOrderId = null,
            InventoryReturnId = entity.Id
        };

        foreach (var item in activeItems)
        {
            var stock = item.ProductStock;
            if (stock is null) continue;

            var previousUnits = stock.AvailableQuantity;
            var previousCost = stock.WeightedAverageCost;
            var returnQty = item.ReturnedQuantity;

            var latestKardex = await _unitOfWork.Kardex.Entities
                .AsNoTracking()
                .Where(k =>
                    k.DeletedAt == null &&
                    k.ProductId == stock.ProductId &&
                    k.CostCenterId == entity.CostCenterId)
                .OrderByDescending(k => k.CreatedAt)
                .ThenByDescending(k => k.TransactionDate)
                .ThenByDescending(k => k.TransactionTime)
                .Select(k => new { k.AverageCost, k.UnitCost })
                .FirstOrDefaultAsync(ct);

            var unitCost = latestKardex is { AverageCost: > 0m }
                ? latestKardex.AverageCost
                : latestKardex is { UnitCost: > 0m }
                    ? latestKardex.UnitCost
                    : (previousCost > 0m ? previousCost : item.UnitCost);

            item.UnitCost = unitCost;

            entryAdditionalData.Items.Add(new PurchaseOrderEntryAdditionalItem
            {
                ProductId = stock.ProductId,
                ProductName = stock.Product?.ProductName,
                ProductCode = stock.Product?.Code,
                Quantity = returnQty,
                UnitPrice = unitCost,
                OriginalCurrency = Currency.NIO,
                OriginalUnitPrice = Math.Round(unitCost, 2, MidpointRounding.AwayFromZero),
                UnitMeasureId = stock.UnitMeasureId,
                UnitMeasureName = stock.UnitMeasure?.Name,
                UnitMeasureSymbol = stock.UnitMeasure?.Symbol,
                CostCenterId = entity.CostCenterId,
                CostCenterName = entity.CostCenter?.CostCenterName,
                CostCenterCode = entity.CostCenter?.CostCenterCode,
                CostCenterDescription = entity.CostCenter?.Description,
                CostCenterCoilCode = entity.CostCenter?.CoilCode
            });

            var newTotalUnits = previousUnits + returnQty;
            // Una devolución reingresa al último costo promedio vigente y no altera el costo promedio.
            var newAverageCost = unitCost;

            var returnInputTotal = Math.Round(returnQty * unitCost, 2, MidpointRounding.AwayFromZero);
            var returnKardexTotal = Math.Round(newTotalUnits * newAverageCost, 2, MidpointRounding.AwayFromZero);

            var returnKardex = new Kardex
            {
                Id = Guid.NewGuid(),
                KardexType = KardexType.Operational,
                ReferenceType = ReferenceType.None,
                MovementType = KardexMovementType.Returns,
                Units = returnQty,
                UnitCost = unitCost,
                TotalInput = returnInputTotal,
                TotalOutput = 0m,
                TotalUnits = newTotalUnits,
                AverageCost = newAverageCost,
                TotalKardex = returnKardexTotal,
                TransactionDate = DateOnly.FromDateTime(localNow),
                TransactionTime = TimeOnly.FromDateTime(localNow),
                ProductId = stock.ProductId,
                MovementByUserId = request.UserId,
                WorkAreaId = entity.WorkAreaId,
                CostCenterId = entity.CostCenterId,
                InventoryEntryId = inventoryEntry.Id,
                InventoryOutputId = entity.InventoryOutputRequest?.InventoryOutput?.Id
            };

            await _unitOfWork.Kardex.RegisterKardexMovement(returnKardex);

            if (restoresAvailableStock)
            {
                stock.AvailableQuantity = newTotalUnits;
                stock.WeightedAverageCost = newAverageCost;
            }
            else
            {
                var adjustmentOutputTotal = Math.Round(returnQty * newAverageCost, 3);
                var afterExitUnits = previousUnits;
                var afterExitTotal = Math.Round(afterExitUnits * previousCost, 3);

                var exitKardex = new Kardex
                {
                    Id = Guid.NewGuid(),
                    KardexType = KardexType.Administrative,
                    ReferenceType = ReferenceType.None,
                    MovementType = KardexMovementType.Exit,
                    Units = returnQty,
                    UnitCost = newAverageCost,
                    TotalInput = 0m,
                    TotalOutput = adjustmentOutputTotal,
                    TotalUnits = afterExitUnits,
                    AverageCost = previousCost,
                    TotalKardex = afterExitTotal,
                    TransactionDate = DateOnly.FromDateTime(localNow),
                    TransactionTime = TimeOnly.FromDateTime(localNow.AddSeconds(1)),
                    ProductId = stock.ProductId,
                    MovementByUserId = request.UserId,
                    WorkAreaId = entity.WorkAreaId,
                    CostCenterId = entity.CostCenterId,
                    InventoryEntryId = inventoryEntry.Id,
                    InventoryOutputId = entity.InventoryOutputRequest?.InventoryOutput?.Id
                };

                await _unitOfWork.Kardex.RegisterKardexMovement(exitKardex);
            }

            if (stock.AvailableQuantity <= 0)
                stock.Status = ProductStockStatus.Empty;
            else if (stock.AvailableQuantity <= stock.MinimumStock)
                stock.Status = ProductStockStatus.LowBalance;
            else
                stock.Status = ProductStockStatus.Stable;

            await _unitOfWork.ProductStocks.UpdateAsync(stock);
        }

        inventoryEntry.AdditionalData = JsonSerializer.Serialize(entryAdditionalData, JsonManager.SnakeCaseOptions);
        await _unitOfWork.InventoryEntries.RegisterInventoryEntry(inventoryEntry);

        entity.ResolutionType = request.ResolutionType;
        entity.ResolutionNotes = request.ResolutionNotes?.Trim();
        entity.CreditNoteOrReceiptNumber = request.CreditNoteOrReceiptNumber?.Trim();
        entity.Status = InventoryReturnStatus.Completed;
        entity.ResolvedByUserId = request.UserId;
        entity.ResolvedAt = nowUtc;

        await _unitOfWork.InventoryReturns.UpdateAsync(entity);
        await _unitOfWork.SaveChangesAsync(ct);

        return Unit.Value;
    }

    private static List<EntryEvidenceImage> ExtractEvidenceImages(string? returnAdditionalDataJson)
    {
        if (string.IsNullOrWhiteSpace(returnAdditionalDataJson)) return [];

        try
        {
            var data = JsonSerializer.Deserialize<InventoryReturnAdditionalData>(returnAdditionalDataJson);
            return [.. (data?.EvidenceImages ?? [])
                .Where(img => !string.IsNullOrWhiteSpace(img.ImageUrl))
                .Select(img => new EntryEvidenceImage
                {
                    ImageId = img.ImageId,
                    ImageUrl = img.ImageUrl
                })];
        }
        catch
        {
            return [];
        }
    }
}
