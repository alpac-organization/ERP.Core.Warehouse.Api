using System.Text.Json;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;
using ERP.Core.Application.Commons.Interfaces.AWS;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Inventory;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Features.InventoryReturns.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.InventoryReturns.v1.Handlers;

public class CreateInventoryReturnHandler(
    IUnitOfWork unitOfWork,
    IErrorManager errorManager,
    IS3StorageService s3StorageService)
    : BaseValidatorHandler<CreateInventoryReturnCommand, Guid>(unitOfWork, errorManager)
{
    public override async Task<Guid> Handle(CreateInventoryReturnCommand request, CancellationToken ct)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode, ct);
        if (!access.IsSuccess) return access.ErrorResponse;

        if (request.Items is null || request.Items.Count == 0)
            return _errorManager.ThrowBadRequest<Guid>(
                "Debe seleccionar al menos un producto para devolver.",
                "ERP:INVENTORY_RETURN_ITEMS_REQUIRED");

        var validEvidenceBase64 = (request.EvidenceImagesBase64 ?? [])
            .Where(img => !string.IsNullOrWhiteSpace(img))
            .ToList();

        if (validEvidenceBase64.Count == 0)
            return _errorManager.ThrowBadRequest<Guid>(
                "Debe adjuntar al menos una imagen de evidencia fotográfica.",
                "ERP:INVENTORY_RETURN_EVIDENCE_REQUIRED");

        var output = await _unitOfWork.InventoryOutputs.Entities
            .Include(o => o.Branch)
            .Include(o => o.SupplyRequest)
                .ThenInclude(s => s.SupplyRequestItems)
                    .ThenInclude(i => i.ProductStock)
            .Include(o => o.FuelRequest)
                .ThenInclude(f => f.ProductStock)
            .Include(o => o.KardexMovements)
            .Where(o =>
                o.Id == request.InventoryOutputId &&
                o.DeletedAt == null &&
                o.Branch.CompanyId == request.CompanyId)
            .FirstOrDefaultAsync(ct);

        if (output is null)
            return _errorManager.ThrowNotFound<Guid>(
                "La salida de inventario no fue encontrada.",
                "ERP:INVENTORY_OUTPUT_NOT_FOUND");

        if (output.Status != InventoryOutputsStatus.Dispatched)
            return _errorManager.ThrowBadRequest<Guid>(
                "Solo se pueden registrar devoluciones de salidas despachadas.",
                "ERP:INVENTORY_OUTPUT_NOT_DISPATCHED");

        var originalRequesterId = output.SupplyRequest?.RequestedByUserId ?? output.FuelRequest?.RequestedByUserId;
        var isAdministrator = access.Role?.RoleType == RoleType.Administrator;
        if (!isAdministrator && originalRequesterId != request.UserId)
            return _errorManager.ThrowUnauthorized<Guid>(
                "Solo el usuario que solicitó la salida puede generar la devolución.",
                "ERP:INVENTORY_RETURN_ONLY_REQUESTER");

        var dispatchedByStock = new Dictionary<Guid, (decimal Quantity, ProductStock Stock)>();
        if (output.SupplyRequest is not null)
        {
            foreach (var item in output.SupplyRequest.SupplyRequestItems.Where(i => i.IsActive && i.DeletedAt == null))
            {
                if (dispatchedByStock.TryGetValue(item.ProductStockId, out var existing))
                    dispatchedByStock[item.ProductStockId] = (existing.Quantity + item.Amount, existing.Stock);
                else
                    dispatchedByStock[item.ProductStockId] = (item.Amount, item.ProductStock);
            }
        }
        else if (output.FuelRequest is not null)
        {
            dispatchedByStock[output.FuelRequest.ProductStockId] = (
                output.FuelRequest.RequestedQuantity,
                output.FuelRequest.ProductStock);
        }

        if (dispatchedByStock.Count == 0)
            return _errorManager.ThrowBadRequest<Guid>(
                "La salida no contiene ítems despachados válidos para devolución.",
                "ERP:INVENTORY_OUTPUT_NO_ITEMS");

        var alreadyReturnedList = await _unitOfWork.InventoryReturnItems.Entities
            .AsNoTracking()
            .Where(i =>
                i.DeletedAt == null &&
                i.InventoryReturn.DeletedAt == null &&
                i.InventoryReturn.InventoryOutputId == output.Id &&
                i.InventoryReturn.Status != InventoryReturnStatus.Rejected &&
                i.InventoryReturn.Status != InventoryReturnStatus.Annulled)
            .GroupBy(i => i.ProductStockId)
            .Select(g => new { ProductStockId = g.Key, Total = g.Sum(x => x.ReturnedQuantity) })
            .ToListAsync(ct);

        var alreadyReturnedByStock = alreadyReturnedList.ToDictionary(x => x.ProductStockId, x => x.Total);
        var returnItems = new List<InventoryReturnItem>();

        foreach (var itemInput in request.Items)
        {
            if (itemInput.ReturnedQuantity <= 0)
                return _errorManager.ThrowBadRequest<Guid>(
                    "La cantidad a devolver debe ser mayor a cero.",
                    "ERP:INVENTORY_RETURN_INVALID_QUANTITY");

            if (decimal.Round(itemInput.ReturnedQuantity, 3) != itemInput.ReturnedQuantity)
                return _errorManager.ThrowBadRequest<Guid>(
                    "La cantidad a devolver admite máximo 3 decimales.",
                    "ERP:INVENTORY_RETURN_INVALID_DECIMALS");

            if (!dispatchedByStock.TryGetValue(itemInput.ProductStockId, out var dispatchedInfo))
                return _errorManager.ThrowBadRequest<Guid>(
                    "Uno de los productos seleccionados no pertenece a la salida indicada.",
                    "ERP:INVENTORY_RETURN_ITEM_NOT_IN_OUTPUT");

            var alreadyReturned = alreadyReturnedByStock.GetValueOrDefault(itemInput.ProductStockId, 0m);
            var remainingReturnable = dispatchedInfo.Quantity - alreadyReturned;

            if (itemInput.ReturnedQuantity > remainingReturnable)
                return _errorManager.ThrowBadRequest<Guid>(
                    $"La cantidad a devolver ({itemInput.ReturnedQuantity:0.###}) excede el saldo devolvible ({remainingReturnable:0.###}).",
                    "ERP:INVENTORY_RETURN_QUANTITY_EXCEEDED");

            var latestKardex = await _unitOfWork.Kardex.Entities
                .AsNoTracking()
                .Where(k =>
                    k.DeletedAt == null &&
                    k.ProductId == dispatchedInfo.Stock.ProductId &&
                    k.CostCenterId == output.CostCenterId)
                .OrderByDescending(k => k.CreatedAt)
                .ThenByDescending(k => k.TransactionDate)
                .ThenByDescending(k => k.TransactionTime)
                .Select(k => new { k.AverageCost, k.UnitCost })
                .FirstOrDefaultAsync(ct);

            var unitCost = latestKardex is { AverageCost: > 0m }
                ? latestKardex.AverageCost
                : latestKardex is { UnitCost: > 0m }
                    ? latestKardex.UnitCost
                    : dispatchedInfo.Stock.WeightedAverageCost;

            returnItems.Add(new InventoryReturnItem
            {
                Id = Guid.NewGuid(),
                ProductStockId = itemInput.ProductStockId,
                UnitMeasureId = dispatchedInfo.Stock.UnitMeasureId,
                DispatchedQuantity = dispatchedInfo.Quantity,
                ReturnedQuantity = itemInput.ReturnedQuantity,
                UnitCost = unitCost,
                ConditionNotes = itemInput.ConditionNotes?.Trim()
            });
        }

        var uploadedEvidence = new List<ReturnEvidenceImage>(validEvidenceBase64.Count);
        foreach (var imageBase64 in validEvidenceBase64)
        {
            var imageUrl = await s3StorageService.UploadImageAsync(
                "Warehouse",
                "InventoryReturns",
                imageBase64,
                ct);

            uploadedEvidence.Add(new ReturnEvidenceImage
            {
                ImageId = Guid.NewGuid(),
                ImageUrl = imageUrl
            });
        }

        var additionalData = new InventoryReturnAdditionalData
        {
            EvidenceImages = uploadedEvidence
        };

        var returnId = Guid.NewGuid();
        var warehouseId = output.SupplyRequest?.WarehouseId ?? output.FuelRequest?.WarehouseId;
        var branchCode = (output.Branch?.BranchCode ?? string.Empty).Trim().ToUpperInvariant();
        var prefix = string.IsNullOrWhiteSpace(branchCode) ? "DEV-" : $"DEV-{branchCode}-";

        await _unitOfWork.ExecuteWithUniqueCodeRetryAsync(async token =>
        {
            var existingCodes = await _unitOfWork.InventoryReturns.Entities
                .AsNoTracking()
                .IgnoreQueryFilters()
                .Where(r => r.BranchId == output.BranchId && r.Code.StartsWith(prefix))
                .Select(r => r.Code)
                .ToListAsync(token);

            var maxSequence = 0;
            foreach (var existingCode in existingCodes)
            {
                if (existingCode.Length > prefix.Length &&
                    int.TryParse(existingCode[prefix.Length..], out var seq) &&
                    seq > maxSequence)
                {
                    maxSequence = seq;
                }
            }

            var entity = new InventoryReturn
            {
                Id = returnId,
                Code = $"{prefix}{(maxSequence + 1):D3}",
                Reason = request.Reason,
                Status = InventoryReturnStatus.PendingApproval,
                Observations = request.Observations?.Trim(),
                AdditionalData = JsonSerializer.Serialize(additionalData),
                InventoryOutputId = output.Id,
                BranchId = output.BranchId,
                WorkAreaId = output.WorkAreaId,
                CostCenterId = output.CostCenterId,
                WarehouseId = warehouseId,
                PurchaseOrderId = request.PurchaseOrderId,
                RequestedByUserId = request.UserId,
                Items = returnItems
            };

            await _unitOfWork.InventoryReturns.RegisterInventoryReturn(entity);
            await _unitOfWork.SaveChangesAsync(token);
        }, ct);

        return returnId;
    }
}
