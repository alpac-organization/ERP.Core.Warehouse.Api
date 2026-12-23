using System.Text.Json;
using MediatR;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;
using ERP.Core.Application.Commons.Utils;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Inventory;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Services;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Features.InventoryReturns.v1.Commands;
using ERP.Core.Warehouse.Api.Application.Features.PurchaseOrders.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.InventoryReturns.v1.Handlers;

public class ReviewInventoryReturnHandler(
    IUnitOfWork unitOfWork,
    IErrorManager errorManager,
    ICodeGenerator codeGenerator)
    : BaseValidatorHandler<ReviewInventoryReturnCommand, Unit>(unitOfWork, errorManager)
{
    public override async Task<Unit> Handle(ReviewInventoryReturnCommand request, CancellationToken ct)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode, ct);
        if (!access.IsSuccess) return access.ErrorResponse;

        if (access.Role?.RoleType is not (RoleType.Administrator or RoleType.Manager))
            return _errorManager.ThrowUnauthorized<Unit>(
                "Solo gerentes o administradores pueden aprobar o rechazar devoluciones.",
                "ERP:INVALID_ACCESS");

        var entity = await _unitOfWork.InventoryReturns.Entities
            .Include(r => r.Branch)
            .Include(r => r.CostCenter)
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

        if (access.Role?.RoleType != RoleType.Administrator && entity.BranchId != access.Profile.BranchId)
            return _errorManager.ThrowUnauthorized<Unit>(
                "No tiene permisos para aprobar o rechazar devoluciones de otra sucursal.",
                "ERP:INVALID_ACCESS");

        if (entity.Status != InventoryReturnStatus.PendingApproval)
            return _errorManager.ThrowBadRequest<Unit>(
                "Solo se pueden aprobar o rechazar devoluciones pendientes de aprobación.",
                "ERP:INVENTORY_RETURN_INVALID_STATUS");

        if (!request.Approve && string.IsNullOrWhiteSpace(request.RejectionReason))
            return _errorManager.ThrowBadRequest<Unit>(
                "Debe indicar el motivo de rechazo.",
                "ERP:INVENTORY_RETURN_REJECTION_REASON_REQUIRED");

        entity.Status = request.Approve
            ? InventoryReturnStatus.Approved
            : InventoryReturnStatus.Rejected;
        entity.ApprovedByUserId = request.UserId;
        entity.ApprovedAt = DateTime.UtcNow;
        entity.RejectionReason = request.Approve ? null : request.RejectionReason?.Trim();

        if (request.Approve)
        {
            var activeItems = entity.Items
                .Where(i => i.DeletedAt == null && i.ReturnedQuantity > 0)
                .ToList();

            if (activeItems.Count == 0)
                return _errorManager.ThrowBadRequest<Unit>(
                    "La devolución no tiene ítems activos para generar la entrada de inventario.",
                    "ERP:INVENTORY_RETURN_NO_ITEMS");

            var branchCode = (entity.Branch?.BranchCode ?? string.Empty).ToUpperInvariant();
            var (isCodeGenerated, generatedEntryCode) =
                await codeGenerator.GenerateCodeToInventoryPendingInputs(branchCode, ct);

            if (!isCodeGenerated || string.IsNullOrWhiteSpace(generatedEntryCode))
                return _errorManager.ThrowBadRequest<Unit>(
                    "Ocurrió un error al generar el código para la entrada de inventario.",
                    "ERP:01");

            var productIds = activeItems
                .Where(i => i.ProductStock is not null)
                .Select(i => i.ProductStock!.ProductId)
                .Distinct()
                .ToList();

            var latestKardexRows = await _unitOfWork.Kardex.Entities
                .AsNoTracking()
                .Where(k =>
                    k.DeletedAt == null &&
                    k.CostCenterId == entity.CostCenterId &&
                    productIds.Contains(k.ProductId))
                .OrderByDescending(k => k.CreatedAt)
                .ThenByDescending(k => k.TransactionDate)
                .ThenByDescending(k => k.TransactionTime)
                .Select(k => new { k.ProductId, k.AverageCost, k.UnitCost })
                .ToListAsync(ct);

            var latestKardexByProduct = latestKardexRows
                .GroupBy(k => k.ProductId)
                .ToDictionary(g => g.Key, g => g.First());

            var entryAdditionalData = new PurchaseOrderEntryAdditionalData
            {
                PurchaseOrderId = null,
                ProcessedByUserId = access.User.Id,
                ProcessedByUserName = access.User.Fullname,
                EvidenceImages = ExtractEvidenceImages(entity.AdditionalData),
                Items = [.. activeItems.Select(item =>
                {
                    var stock = item.ProductStock;
                    var latest = stock is not null && latestKardexByProduct.TryGetValue(stock.ProductId, out var found)
                        ? found
                        : null;
                    var unitCost = latest is { AverageCost: > 0m }
                        ? latest.AverageCost
                        : latest is { UnitCost: > 0m }
                            ? latest.UnitCost
                            : (stock?.WeightedAverageCost > 0m ? stock.WeightedAverageCost : item.UnitCost);

                    return new PurchaseOrderEntryAdditionalItem
                    {
                        ProductId = stock?.ProductId ?? Guid.Empty,
                        ProductName = stock?.Product?.ProductName,
                        ProductCode = stock?.Product?.Code,
                        Quantity = item.ReturnedQuantity,
                        UnitPrice = unitCost,
                        OriginalCurrency = Currency.NIO,
                        OriginalUnitPrice = Math.Round(unitCost, 2, MidpointRounding.AwayFromZero),
                        UnitMeasureId = stock?.UnitMeasureId ?? Guid.Empty,
                        UnitMeasureName = stock?.UnitMeasure?.Name,
                        UnitMeasureSymbol = stock?.UnitMeasure?.Symbol,
                        CostCenterId = entity.CostCenterId,
                        CostCenterName = entity.CostCenter?.CostCenterName,
                        CostCenterCode = entity.CostCenter?.CostCenterCode,
                        CostCenterDescription = entity.CostCenter?.Description,
                        CostCenterCoilCode = entity.CostCenter?.CoilCode
                    };
                })]
            };

            var pendingEntry = new InventoryEntry
            {
                Id = Guid.NewGuid(),
                Code = generatedEntryCode.ToUpperInvariant(),
                Observations = string.IsNullOrWhiteSpace(entity.Observations)
                    ? $"Entrada pendiente por devolución {entity.Code}"
                    : $"Devolución {entity.Code} - {entity.Observations.Trim()}",
                EntryType = EntryType.Return,
                EntryStatus = EntryStatus.PendingReview,
                WorkAreaId = entity.WorkAreaId,
                BranchId = entity.BranchId,
                PurchaseOrderId = null,
                InventoryReturnId = entity.Id,
                AdditionalData = JsonSerializer.Serialize(entryAdditionalData, JsonManager.SnakeCaseOptions)
            };

            await _unitOfWork.InventoryEntries.RegisterInventoryEntry(pendingEntry);
        }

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
