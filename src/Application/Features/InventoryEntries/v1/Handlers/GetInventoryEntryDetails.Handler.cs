using System.Text.Json;

using AutoMapper;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Utils;
using ERP.Core.Application.Commons.Interfaces;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Bases;
using ERP.Core.Database.Domain.Entities.Catalogs;
using ERP.Core.Database.Domain.Entities.Inventory;
using ERP.Core.Database.Domain.Entities.Shopping;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Commons.Mappings;
using ERP.Core.Warehouse.Api.Application.Features.InventoryEntries.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.InventoryEntries.v1.Queries;
using ERP.Core.Warehouse.Api.Application.Features.PurchaseOrders.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.InventoryEntries.v1.Handlers
{
    public class GetInventoryEntryDetailsHandler(IUnitOfWork unitOfWork, IErrorManager errorManager, IMapper mapper)
        : BaseValidatorHandler<GetInventoryEntryDetailsQuery, InventoryEntryDetailDto>(unitOfWork, errorManager)
    {
        public override async Task<InventoryEntryDetailDto> Handle(GetInventoryEntryDetailsQuery request, CancellationToken cancellationToken)
        {
            var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);

            if (!access.IsSuccess)
            {
                return access.ErrorResponse!;
            }

            var profileCompanyId = access.Profile.CompanyId;

            IQueryable<InventoryEntry> inventoryEntriesQuery = _unitOfWork.InventoryEntries.Entities
                .AsNoTracking()
                .AsSplitQuery()
                .Include(entry => entry.Branch)
                .Include(entry => entry.WorkArea)
                .Include(entry => entry.PurchaseOrder)
                    .ThenInclude(purchaseOrder => purchaseOrder!.Supplier)
                .Include(entry => entry.PurchaseOrder)
                    .ThenInclude(purchaseOrder => purchaseOrder!.ReviewedByUser)
                .Include(entry => entry.PurchaseOrder)
                    .ThenInclude(purchaseOrder => purchaseOrder!.PurchaseOrderItems)
                        .ThenInclude(orderItem => orderItem.Product)
                            .ThenInclude(product => product.CostCenter)
                .Include(entry => entry.PurchaseOrder)
                    .ThenInclude(purchaseOrder => purchaseOrder!.PurchaseOrderItems)
                        .ThenInclude(orderItem => orderItem.Product)
                            .ThenInclude(product => product.UnitMeasure)
                .Include(entry => entry.PurchaseOrder)
                    .ThenInclude(purchaseOrder => purchaseOrder!.PurchaseOrderItems)
                        .ThenInclude(orderItem => orderItem.Product)
                            .ThenInclude(product => product.Category)
                .Include(entry => entry.PurchaseOrder)
                    .ThenInclude(purchaseOrder => purchaseOrder!.PurchaseRequest)
                        .ThenInclude(purchaseRequest => purchaseRequest.WorkArea)
                .Include(entry => entry.PurchaseOrder)
                    .ThenInclude(purchaseOrder => purchaseOrder!.PurchaseRequest)
                        .ThenInclude(purchaseRequest => purchaseRequest.CostCenter)
                .Include(entry => entry.PurchaseOrder)
                    .ThenInclude(purchaseOrder => purchaseOrder!.PurchaseRequest)
                        .ThenInclude(purchaseRequest => purchaseRequest.RegistrationUser)
                            .ThenInclude(user => user.Profiles
                                .Where(profile => profile.CompanyId == profileCompanyId)
                                .Take(1))
                            .ThenInclude(profile => profile.WorkArea)
                .Include(entry => entry.PurchaseOrder)
                    .ThenInclude(purchaseOrder => purchaseOrder!.PurchaseRequest)
                        .ThenInclude(purchaseRequest => purchaseRequest.AnnulledByUser)
                .Include(entry => entry.PurchaseOrder)
                    .ThenInclude(purchaseOrder => purchaseOrder!.PurchaseRequest)
                        .ThenInclude(purchaseRequest => purchaseRequest.PurchaseRequestItems)
                            .ThenInclude(item => item.Product)
                                .ThenInclude(product => product.CostCenter)
                .Include(entry => entry.PurchaseOrder)
                    .ThenInclude(purchaseOrder => purchaseOrder!.PurchaseRequest)
                        .ThenInclude(purchaseRequest => purchaseRequest.PurchaseRequestItems)
                            .ThenInclude(item => item.Product)
                                .ThenInclude(product => product.UnitMeasure)
                .Include(entry => entry.PurchaseOrder)
                    .ThenInclude(purchaseOrder => purchaseOrder!.PurchaseRequest)
                        .ThenInclude(purchaseRequest => purchaseRequest.PurchaseRequestItems)
                            .ThenInclude(item => item.Product)
                                .ThenInclude(product => product.Category)
                .Include(entry => entry.PurchaseOrder)
                    .ThenInclude(purchaseOrder => purchaseOrder!.PurchaseRequest)
                        .ThenInclude(purchaseRequest => purchaseRequest.PurchaseRequestItems)
                            .ThenInclude(item => item.Quotations.Where(quotation =>
                                quotation.IsActive &&
                                quotation.DeletedAt == null &&
                                quotation.IsAcceptedForPurchase))
                                .ThenInclude(quotation => quotation.Supplier)
                .Include(entry => entry.PurchaseOrder)
                    .ThenInclude(purchaseOrder => purchaseOrder!.PurchaseRequest)
                        .ThenInclude(purchaseRequest => purchaseRequest.PurchaseRequestItems)
                            .ThenInclude(item => item.Quotations.Where(quotation =>
                                quotation.IsActive &&
                                quotation.DeletedAt == null &&
                                quotation.IsAcceptedForPurchase))
                                .ThenInclude(quotation => quotation.SupplierProduct);

            var roleType = access.Role?.RoleType;
            var isAdministrator = roleType == RoleType.Administrator;
            var isManager = roleType == RoleType.Manager;

            inventoryEntriesQuery = inventoryEntriesQuery
                .Where(entry => entry.Branch.CompanyId == request.CompanyId);

            if (!isAdministrator)
            {
                inventoryEntriesQuery = inventoryEntriesQuery
                    .Where(entry => entry.BranchId == access.Profile.BranchId);
            }

            if (!isAdministrator && !isManager)
            {
                var operatorAreaId = access.Profile.AreaId;
                inventoryEntriesQuery = inventoryEntriesQuery
                    .Where(entry =>
                        entry.PurchaseOrder != null && entry.PurchaseOrder.PurchaseRequest != null
                            ? entry.PurchaseOrder.PurchaseRequest.AreaId == operatorAreaId
                            : entry.WorkAreaId == operatorAreaId);
            }

            var inventoryEntry = await inventoryEntriesQuery
                .FirstOrDefaultAsync(entry => entry.Id == request.InventoryEntryId && entry.DeletedAt == null, cancellationToken);

            if (inventoryEntry is null)
            {
                return _errorManager.ThrowNotFound<InventoryEntryDetailDto>(
                    "La entrada de inventario no fue encontrada.",
                    "ERP:INVENTORY_ENTRY_NOT_FOUND");
            }

            var detail = mapper.Map<InventoryEntryDetailDto>(inventoryEntry);

            detail.InvoiceNumber = inventoryEntry.InvoiceNumber;
            detail.InvoiceDate = inventoryEntry.InvoiceDate;

            var purchaseOrder = inventoryEntry.PurchaseOrder;
            var purchaseRequest = purchaseOrder?.PurchaseRequest;
            var supplierName = purchaseOrder?.Supplier?.SuppliersLegalName
                ?? purchaseOrder?.Supplier?.CommercialName;

            detail.PurchaseOrderId = purchaseOrder?.Id ?? inventoryEntry.PurchaseOrderId;
            detail.PurchaseOrderCode = purchaseOrder?.Code;
            detail.SupplierId = purchaseOrder?.SupplierId;
            detail.SupplierName = supplierName;
            detail.SupplierIdentification = purchaseOrder?.Supplier?.IdentificationNumber;
            detail.ApprovedByUserInformation = mapper.Map<UserInformation?>(purchaseOrder?.ReviewedByUser);
            detail.ProcessedAt = purchaseOrder?.CreatedAt;

            if (inventoryEntry.EntryType == EntryType.InventoryAdjustment)
            {
                var adjustment = await _unitOfWork.InventoryAdjustmentRequests.Entities
                    .AsNoTracking()
                    .Include(adj => adj.RequestedByUser)
                    .Include(adj => adj.ReviewedByUser)
                    .Where(adj => adj.InventoryEntryId == inventoryEntry.Id && adj.DeletedAt == null)
                    .FirstOrDefaultAsync(cancellationToken);

                if (adjustment is not null)
                {
                    detail.ProcessedByUserInformation = mapper.Map<UserInformation?>(adjustment.RequestedByUser);
                    detail.ApprovedByUserInformation = mapper.Map<UserInformation?>(adjustment.ReviewedByUser);
                    detail.ProcessedAt = adjustment.CreatedAt;
                }
            }

            if (inventoryEntry.EntryStatus == EntryStatus.ApprovedEntry)
            {
                var entryKardex = await _unitOfWork.Kardex.Entities
                    .AsNoTracking()
                    .Include(k => k.User)
                    .Where(k => k.InventoryEntryId == inventoryEntry.Id && k.DeletedAt == null)
                    .OrderBy(k => k.CreatedAt)
                    .Select(k => new
                    {
                        k.User,
                        k.TransactionDate,
                        k.TransactionTime,
                        k.CreatedAt
                    })
                    .FirstOrDefaultAsync(cancellationToken);

                if (entryKardex is not null)
                {
                    detail.RegisteredByUserInformation = mapper.Map<UserInformation?>(entryKardex.User);
                    detail.RegisteredAt = entryKardex.TransactionDate.ToDateTime(entryKardex.TransactionTime);
                }
            }

            var orderItemsById = (purchaseOrder?.PurchaseOrderItems ?? [])
                .Where(item => item.DeletedAt == null)
                .ToDictionary(item => item.Id);

            PurchaseOrderEntryAdditionalData? additionalData = null;

            if (!string.IsNullOrWhiteSpace(inventoryEntry.AdditionalData))
            {
                try
                {
                    additionalData = JsonSerializer.Deserialize<PurchaseOrderEntryAdditionalData>(
                        inventoryEntry.AdditionalData,
                        JsonManager.SnakeCaseOptions);
                }
                catch (JsonException)
                {
                    // Si el additional_data no tiene el formato esperado, se usa la información relacional.
                }
            }

            if (additionalData is not null)
            {
                detail.PurchaseOrderId = additionalData.PurchaseOrderId ?? detail.PurchaseOrderId;
                detail.SupplierId = additionalData.SupplierId ?? detail.SupplierId;
                detail.SupplierName = additionalData.SupplierName ?? detail.SupplierName;
                detail.ExchangeRateApplied = additionalData.ExchangeRateApplied;
                detail.ExchangeRateDate = additionalData.ExchangeRateDate;
                detail.EvidenceImages = [.. (additionalData.EvidenceImages ?? [])
                    .Select(image => new InventoryEntryEvidenceImageDto
                    {
                        ImageId = image.ImageId,
                        ImageUrl = image.ImageUrl
                    })];

                if (additionalData.ProcessedByUserId.HasValue && additionalData.ProcessedByUserId.Value != Guid.Empty)
                {
                    if (purchaseOrder?.ReviewedByUser?.Id == additionalData.ProcessedByUserId.Value)
                    {
                        detail.ProcessedByUserInformation = detail.ApprovedByUserInformation;
                    }
                    else
                    {
                        var processedUser = await _unitOfWork.Users.Entities
                            .AsNoTracking()
                            .FirstOrDefaultAsync(u => u.Id == additionalData.ProcessedByUserId.Value, cancellationToken);
                        detail.ProcessedByUserInformation = mapper.Map<UserInformation?>(processedUser);
                    }
                }
            }

            detail.ProcessedByUserInformation ??= detail.ApprovedByUserInformation;

            if (additionalData?.Items is { Count: > 0 })
            {
                List<Guid> missingCostCenterIds = [.. additionalData.Items
                    .Where(item => item.CostCenterId.HasValue && string.IsNullOrWhiteSpace(item.CostCenterName))
                    .Select(item => item.CostCenterId!.Value)
                    .Distinct()];

                Dictionary<Guid, CostCenter> extraCostCenters = missingCostCenterIds.Count > 0
                    ? await _unitOfWork.CostCenters.Entities
                        .AsNoTracking()
                        .Where(cc => missingCostCenterIds.Contains(cc.Id))
                        .ToDictionaryAsync(cc => cc.Id, cancellationToken)
                    : [];

                List<Guid> missingCategoryProductIds = [.. additionalData.Items
                    .Where(item =>
                        !item.PurchaseOrderItemId.HasValue ||
                        !orderItemsById.TryGetValue(item.PurchaseOrderItemId.Value, out var existingOrderItem) ||
                        existingOrderItem.Product?.Category is null)
                    .Select(item => item.ProductId)
                    .Distinct()];

                Dictionary<Guid, string?> extraCategoryNamesByProductId = missingCategoryProductIds.Count > 0
                    ? await _unitOfWork.Products.Entities
                        .AsNoTracking()
                        .Where(p => missingCategoryProductIds.Contains(p.Id))
                        .Select(p => new { p.Id, CategoryName = p.Category != null ? p.Category.Name : null })
                        .ToDictionaryAsync(p => p.Id, p => p.CategoryName, cancellationToken)
                    : [];

                detail.Items = [.. additionalData.Items
                    .Select(item =>
                    {
                        PurchaseOrderItem? orderItem = null;
                        if (item.PurchaseOrderItemId.HasValue)
                        {
                            orderItemsById.TryGetValue(item.PurchaseOrderItemId.Value, out orderItem);
                        }

                        var costCenterInfo = ResolveAdditionalItemCostCenter(
                            item,
                            extraCostCenters,
                            orderItem?.Product?.CostCenter,
                            purchaseRequest?.CostCenter);

                        extraCategoryNamesByProductId.TryGetValue(item.ProductId, out var fallbackCategoryName);

                        return item.ToItemDetailDto(
                            orderItem,
                            costCenterInfo,
                            detail.SupplierId,
                            detail.SupplierName,
                            fallbackCategoryName);
                    })];
            }
            else if (orderItemsById.Count > 0)
            {
                Dictionary<Guid, CostCenter> kardexCostCenterByProductId = [];

                if (inventoryEntry.EntryStatus == EntryStatus.ApprovedEntry)
                {
                    List<Guid> productIds = [.. orderItemsById.Values.Select(i => i.ProductId).Distinct()];
                    var kardexMovements = await _unitOfWork.Kardex.Entities
                        .AsNoTracking()
                        .Include(k => k.CostCenter)
                        .Where(k => k.WorkAreaId == inventoryEntry.WorkAreaId
                                 && k.MovementType == KardexMovementType.Buys
                                 && productIds.Contains(k.ProductId)
                                 && k.DeletedAt == null)
                        .OrderByDescending(k => k.CreatedAt)
                        .ToListAsync(cancellationToken);

                    foreach (var movement in kardexMovements)
                    {
                        if (movement.CostCenter is not null && !kardexCostCenterByProductId.ContainsKey(movement.ProductId))
                        {
                            kardexCostCenterByProductId[movement.ProductId] = movement.CostCenter;
                        }
                    }
                }

                var acceptedQuotations = (purchaseRequest?.PurchaseRequestItems ?? [])
                    .SelectMany(item => item.Quotations)
                    .Where(quotation => purchaseOrder?.SupplierId == null || quotation.SupplierId == purchaseOrder.SupplierId)
                    .GroupBy(quotation => quotation.PurchaseRequestItemId)
                    .ToDictionary(group => group.Key, group => group.First());

                detail.Items = [.. orderItemsById.Values
                    .Select(orderItem =>
                    {
                        Quotation? quotation = null;
                        if (orderItem.PurchaseRequestItemId.HasValue)
                        {
                            acceptedQuotations.TryGetValue(orderItem.PurchaseRequestItemId.Value, out quotation);
                        }

                        kardexCostCenterByProductId.TryGetValue(orderItem.ProductId, out var kardexCostCenter);
                        var resolvedCostCenter = kardexCostCenter
                            ?? orderItem.Product?.CostCenter
                            ?? purchaseRequest?.CostCenter;
                        var costCenterInfo = MapCostCenter(resolvedCostCenter);

                        return orderItem.ToItemDetailDto(
                            quotation,
                            costCenterInfo,
                            detail.SupplierId,
                            detail.SupplierName);
                    })];
            }

            return detail;
        }

        private static CostCenterInformation? ResolveAdditionalItemCostCenter(PurchaseOrderEntryAdditionalItem item, IReadOnlyDictionary<Guid, CostCenter> extraCostCenters, CostCenter? productCostCenter, CostCenter? requestCostCenter)
        {
            if (item.CostCenterId.HasValue)
            {
                if (!string.IsNullOrWhiteSpace(item.CostCenterName))
                {
                    return new CostCenterInformation
                    {
                        CostCenterId = item.CostCenterId.Value,
                        CostCenterName = item.CostCenterName,
                        CostCenterCode = item.CostCenterCode ?? string.Empty,
                        Description = item.CostCenterDescription,
                        CoilCode = item.CostCenterCoilCode ?? 0,
                    };
                }

                if (extraCostCenters.TryGetValue(item.CostCenterId.Value, out var fetched))
                {
                    return MapCostCenter(fetched);
                }
            }

            return MapCostCenter(productCostCenter ?? requestCostCenter);
        }

        private static CostCenterInformation? MapCostCenter(CostCenter? costCenter)
        {
            if (costCenter is null)
            {
                return null;
            }

            return new CostCenterInformation
            {
                CostCenterId = costCenter.Id,
                CostCenterName = costCenter.CostCenterName,
                CostCenterCode = costCenter.CostCenterCode,
                Description = costCenter.Description,
                CoilCode = costCenter.CoilCode,
            };
        }
    }
}
