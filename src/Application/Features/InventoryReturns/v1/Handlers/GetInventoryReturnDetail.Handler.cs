using System.Text.Json;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;
using ERP.Core.Database.Domain.Entities.Inventory;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Features.InventoryReturns.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.InventoryReturns.v1.Queries;

namespace ERP.Core.Warehouse.Api.Application.Features.InventoryReturns.v1.Handlers;

public class GetInventoryReturnDetailHandler(IUnitOfWork unitOfWork, IErrorManager errorManager)
    : BaseValidatorHandler<GetInventoryReturnDetailQuery, InventoryReturnDetailDto>(unitOfWork, errorManager)
{
    public override async Task<InventoryReturnDetailDto> Handle(GetInventoryReturnDetailQuery request, CancellationToken ct)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode, ct);
        if (!access.IsSuccess) return access.ErrorResponse!;

        var entity = await _unitOfWork.InventoryReturns.Entities
            .AsNoTracking()
            .Include(r => r.InventoryOutput)
                .ThenInclude(o => o.SupplyRequest)
            .Include(r => r.InventoryOutput)
                .ThenInclude(o => o.FuelRequest)
            .Include(r => r.Branch)
            .Include(r => r.WorkArea)
            .Include(r => r.CostCenter)
            .Include(r => r.Warehouse)
            .Include(r => r.RequestedByUser)
            .Include(r => r.ApprovedByUser)
            .Include(r => r.ReceivedByUser)
            .Include(r => r.ResolvedByUser)
            .Include(r => r.InventoryEntries)
            .Include(r => r.Items)
                .ThenInclude(i => i.ProductStock)
                    .ThenInclude(ps => ps.Product)
            .Include(r => r.Items)
                .ThenInclude(i => i.UnitMeasure)
            .Where(r =>
                r.Id == request.InventoryReturnId &&
                r.DeletedAt == null &&
                r.Branch.CompanyId == request.CompanyId)
            .FirstOrDefaultAsync(ct);

        if (entity is null)
            return _errorManager.ThrowNotFound<InventoryReturnDetailDto>(
                "La devolución de inventario no fue encontrada.",
                "ERP:INVENTORY_RETURN_NOT_FOUND");

        var evidenceImages = new List<InventoryReturnEvidenceDto>();
        if (!string.IsNullOrWhiteSpace(entity.AdditionalData))
        {
            try
            {
                var additional = JsonSerializer.Deserialize<InventoryReturnAdditionalData>(entity.AdditionalData);
                if (additional?.EvidenceImages is { Count: > 0 })
                {
                    evidenceImages = [.. additional.EvidenceImages.Select(img => new InventoryReturnEvidenceDto
                    {
                        ImageId = img.ImageId,
                        ImageUrl = img.ImageUrl
                    })];
                }
            }
            catch
            {
                // Ignorar JSON malformado en AdditionalData
            }
        }

        return new InventoryReturnDetailDto
        {
            InventoryReturnId = entity.Id,
            Code = entity.Code,
            InventoryOutputId = entity.InventoryOutputId,
            OutputCode = entity.InventoryOutput.Code,
            RequestCode = entity.InventoryOutput.SupplyRequest?.Code ?? entity.InventoryOutput.FuelRequest?.Code,
            RequestType = entity.InventoryOutput.SupplyRequestId.HasValue
                ? "Supply"
                : entity.InventoryOutput.FuelRequestId.HasValue
                    ? "Fuel"
                    : null,
            Reason = entity.Reason,
            Status = entity.Status,
            ResolutionType = entity.ResolutionType,
            Observations = entity.Observations,
            ResolutionNotes = entity.ResolutionNotes,
            RejectionReason = entity.RejectionReason,
            CreditNoteOrReceiptNumber = entity.CreditNoteOrReceiptNumber,
            ActaSignedUrl = entity.ActaSignedUrl,
            BranchId = entity.BranchId,
            BranchName = entity.Branch.BranchName ?? string.Empty,
            WorkAreaId = entity.WorkAreaId,
            WorkAreaName = entity.WorkArea.WorkAreaName ?? string.Empty,
            CostCenterId = entity.CostCenterId,
            CostCenterName = entity.CostCenter.CostCenterName ?? string.Empty,
            WarehouseId = entity.WarehouseId,
            WarehouseName = entity.Warehouse?.Code,
            PurchaseOrderId = entity.PurchaseOrderId,
            RequestedByUserName = entity.RequestedByUser.Fullname ?? string.Empty,
            RequestedByUserEmail = entity.RequestedByUser.Email,
            RequestedByUserPictureUrl = entity.RequestedByUser.PictureUrl,
            ApprovedByUserName = entity.ApprovedByUser?.Fullname,
            ApprovedByUserEmail = entity.ApprovedByUser?.Email,
            ApprovedByUserPictureUrl = entity.ApprovedByUser?.PictureUrl,
            ApprovedAt = entity.ApprovedAt,
            ReceivedByUserName = entity.ReceivedByUser?.Fullname,
            ReceivedByUserEmail = entity.ReceivedByUser?.Email,
            ReceivedByUserPictureUrl = entity.ReceivedByUser?.PictureUrl,
            ReceivedAt = entity.ReceivedAt,
            ResolvedByUserName = entity.ResolvedByUser?.Fullname,
            ResolvedByUserEmail = entity.ResolvedByUser?.Email,
            ResolvedByUserPictureUrl = entity.ResolvedByUser?.PictureUrl,
            ResolvedAt = entity.ResolvedAt,
            CreatedAt = entity.CreatedAt,
            Items = [.. entity.Items
                .Where(i => i.DeletedAt == null)
                .Select(i => new InventoryReturnItemDto
                {
                    InventoryReturnItemId = i.Id,
                    ProductStockId = i.ProductStockId,
                    ProductId = i.ProductStock.ProductId,
                    ProductCode = i.ProductStock.Product.Code ?? string.Empty,
                    ProductName = i.ProductStock.Product.ProductName ?? string.Empty,
                    UnitMeasureId = i.UnitMeasureId,
                    UnitMeasureName = i.UnitMeasure.Name ?? string.Empty,
                    UnitMeasureSymbol = i.UnitMeasure.Symbol ?? string.Empty,
                    DispatchedQuantity = i.DispatchedQuantity,
                    ReturnedQuantity = i.ReturnedQuantity,
                    UnitCost = i.UnitCost,
                    ConditionNotes = i.ConditionNotes
                })],
            EvidenceImages = evidenceImages,
            GeneratedInventoryEntryIds = [.. entity.InventoryEntries
                .Where(e => e.DeletedAt == null)
                .Select(e => e.Id)]
        };
    }
}
