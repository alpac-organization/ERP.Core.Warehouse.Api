using System.Text.Json;

using AutoMapper;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;
using ERP.Core.Application.Commons.Interfaces.AWS;
using ERP.Core.Application.Commons.Utils;
using ERP.Core.Application.ExchangeRates;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Catalogs;
using ERP.Core.Database.Domain.Entities.Inventory;
using ERP.Core.Database.Domain.Entities.Shopping;
using ERP.Core.Database.Domain.Entities.Warehouse;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Commons.Mappings;
using ERP.Core.Warehouse.Api.Application.Features.InventoryEntries.v1.Commands;
using ERP.Core.Warehouse.Api.Application.Features.InventoryEntries.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.PurchaseOrders.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Helpers.Inventory.Interfaces;

namespace ERP.Core.Warehouse.Api.Application.Features.InventoryEntries.v1.Handlers
{
    public class RegisterInventoryEntryHandler(
        IUnitOfWork unitOfWork,
        IErrorManager errorManager,
        IS3StorageService s3StorageService,
        IExchangeRateService exchangeRateService,
        IWeightedAverageCostService weightedAverageCostService,
        IMapper mapper)
        : BaseValidatorHandler<RegisterInventoryEntryCommand, InventoryEntryDto>(unitOfWork, errorManager)
    {
        private const decimal MaxStockQuantityPrecision = 99999.99m;
        private const decimal MaxStockAverageCostPrecision = 999999.99m;

        private static readonly TimeZoneInfo NicaraguaTimeZone =
            TimeZoneInfo.CreateCustomTimeZone("Nicaragua", TimeSpan.FromHours(-6), "Nicaragua", "Nicaragua");

        private sealed record UnconvertedEntryLine(
            PurchaseOrderItem OrderItem,
            Product Product,
            CostCenter CostCenter,
            Quotation? AcceptedQuotation,
            decimal IncomingQuantity,
            decimal OriginalUnitCost,
            Currency OriginalCurrency);

        private sealed record ResolvedEntryLine(
            PurchaseOrderItem OrderItem,
            Product Product,
            CostCenter CostCenter,
            Quotation? AcceptedQuotation,
            decimal IncomingQuantity,
            decimal OriginalUnitCost,
            Currency OriginalCurrency,
            decimal IncomingUnitCostNio,
            decimal? ExchangeRateApplied);

        public override async Task<InventoryEntryDto> Handle(RegisterInventoryEntryCommand request, CancellationToken cancellationToken)
        {
            var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);

            if (!access.IsSuccess)
            {
                return access.ErrorResponse!;
            }

            if (access.Role?.RoleType == RoleType.Supervisor)
            {
                return _errorManager.ThrowUnauthorized<InventoryEntryDto>(
                    "No tiene acceso para realizar esta acción.",
                    "ERP:INVALID_ACCESS");
            }

            var inventoryEntry = await _unitOfWork.InventoryEntries.Entities
                .Include(entry => entry.Branch)
                .Include(entry => entry.WorkArea)
                .Include(entry => entry.InventoryReturn)
                    .ThenInclude(ret => ret!.CostCenter)
                .Include(entry => entry.InventoryReturn)
                    .ThenInclude(ret => ret!.InventoryOutputRequest)
                        .ThenInclude(req => req.InventoryOutput)
                .Include(entry => entry.InventoryReturn)
                    .ThenInclude(ret => ret!.Items)
                        .ThenInclude(item => item.ProductStock)
                            .ThenInclude(ps => ps.Product)
                .Include(entry => entry.InventoryReturn)
                    .ThenInclude(ret => ret!.Items)
                        .ThenInclude(item => item.ProductStock)
                            .ThenInclude(ps => ps.UnitMeasure)
                .Include(entry => entry.PurchaseOrder)
                    .ThenInclude(order => order!.Supplier)
                .Include(entry => entry.PurchaseOrder)
                    .ThenInclude(order => order!.PurchaseRequest)
                        .ThenInclude(purchaseRequest => purchaseRequest.CostCenter)
                .Include(entry => entry.PurchaseOrder)
                    .ThenInclude(order => order!.PurchaseRequest)
                        .ThenInclude(purchaseRequest => purchaseRequest.PurchaseRequestItems)
                            .ThenInclude(requestItem => requestItem.Quotations.Where(q =>
                                q.IsActive &&
                                q.DeletedAt == null &&
                                q.IsAcceptedForPurchase))
                                .ThenInclude(quotation => quotation.SupplierProduct)
                .Include(entry => entry.PurchaseOrder)
                    .ThenInclude(order => order!.PurchaseOrderItems)
                        .ThenInclude(item => item.Product)
                            .ThenInclude(product => product.CostCenter)
                .Include(entry => entry.PurchaseOrder)
                    .ThenInclude(order => order!.PurchaseOrderItems)
                        .ThenInclude(item => item.Product)
                            .ThenInclude(product => product.UnitMeasure)
                .Include(entry => entry.PurchaseOrder)
                    .ThenInclude(order => order!.PurchaseOrderItems)
                        .ThenInclude(item => item.Product)
                            .ThenInclude(product => product.SupplierProducts.Where(sp =>
                                sp.IsActive &&
                                sp.DeletedAt == null))
                .AsSplitQuery()
                .FirstOrDefaultAsync(entry => entry.Id == request.InventoryEntryId && entry.DeletedAt == null, cancellationToken);

            if (inventoryEntry is null)
            {
                return _errorManager.ThrowNotFound<InventoryEntryDto>(
                    "La entrada de inventario no fue encontrada.",
                    "ERP:INVENTORY_ENTRY_NOT_FOUND");
            }

            if (inventoryEntry.Branch is not null && inventoryEntry.Branch.CompanyId != request.CompanyId)
            {
                return _errorManager.ThrowNotFound<InventoryEntryDto>(
                    "La entrada de inventario no fue encontrada.",
                    "ERP:INVENTORY_ENTRY_NOT_FOUND");
            }

            var roleType = access.Role?.RoleType;
            var isAdministrator = roleType == RoleType.Administrator;
            var isManager = roleType == RoleType.Manager;

            if (!isAdministrator && inventoryEntry.BranchId != access.Profile.BranchId)
            {
                return _errorManager.ThrowUnauthorized<InventoryEntryDto>(
                    "No tiene acceso para registrar entradas de inventario de otra sucursal.",
                    "ERP:INVALID_BRANCH_ACCESS");
            }

            if (!isAdministrator && !isManager && inventoryEntry.EntryType != EntryType.Return)
            {
                var effectiveAreaId = inventoryEntry.PurchaseOrder?.PurchaseRequest?.AreaId
                    ?? inventoryEntry.WorkAreaId;

                if (effectiveAreaId != access.Profile.AreaId)
                {
                    return _errorManager.ThrowUnauthorized<InventoryEntryDto>(
                        "No tiene acceso para registrar entradas de inventario de otra área.",
                        "ERP:INVALID_AREA_ACCESS");
                }
            }

            if (inventoryEntry.EntryStatus != EntryStatus.PendingReview)
            {
                return _errorManager.ThrowBadRequest<InventoryEntryDto>(
                    "La entrada de inventario ya fue procesada.",
                    "ERP:INVENTORY_ENTRY_ALREADY_PROCESSED");
            }

            if (inventoryEntry.EntryType == EntryType.Return)
            {
                return await RegisterReturnInventoryEntryAsync(inventoryEntry, request, cancellationToken);
            }

            var isInventoryAdjustment = await _unitOfWork.InventoryAdjustmentRequests.Entities
                .AsNoTracking()
                .AnyAsync(adj => adj.InventoryEntryId == inventoryEntry.Id && adj.DeletedAt == null, cancellationToken);

            if (isInventoryAdjustment)
            {
                return await RegisterAdjustmentInventoryEntryAsync(inventoryEntry, request, cancellationToken);
            }

            if (string.IsNullOrWhiteSpace(request.InvoiceNumber))
            {
                return _errorManager.ThrowBadRequest<InventoryEntryDto>(
                    "El número de factura es obligatorio.",
                    "ERP:INVOICE_NUMBER_REQUIRED");
            }

            var purchaseOrder = inventoryEntry.PurchaseOrder;
            var purchaseRequest = purchaseOrder?.PurchaseRequest;

            if (purchaseOrder is not null &&
                (purchaseRequest is null ||
                 purchaseRequest.RequestType != PurchaseRequestType.Requisition ||
                 purchaseRequest.Destination != DestinationRequest.Operational))
            {
                return _errorManager.ThrowBadRequest<InventoryEntryDto>(
                    "Solo las órdenes de compra de requisiciones operacionales pueden dar entrada a inventario.",
                    "ERP:NON_OPERATIONAL_PURCHASE_REQUEST");
            }

            var activeOrderItems = (purchaseOrder?.PurchaseOrderItems ?? [])
                .Where(item => item.DeletedAt == null)
                .OrderBy(item => item.CreatedAt)
                .ThenBy(item => item.Id)
                .ToList();

            if (activeOrderItems.Count == 0)
            {
                return _errorManager.ThrowBadRequest<InventoryEntryDto>(
                    "La orden de compra asociada no tiene ítems activos para registrar la entrada.",
                    "ERP:INVENTORY_ENTRY_WITHOUT_ITEMS");
            }

            var orderItemsById = activeOrderItems.ToDictionary(item => item.Id);

            if (request.Items is { Count: > 0 } &&
                request.Items.Any(item => !orderItemsById.ContainsKey(item.PurchaseOrderItemId)))
            {
                return _errorManager.ThrowBadRequest<InventoryEntryDto>(
                    "Uno o más ítems no pertenecen a la orden de compra de la entrada.",
                    "ERP:INVENTORY_ENTRY_ITEM_NOT_IN_PURCHASE_ORDER");
            }

            var acceptedQuotationsByRequestItemId = (purchaseRequest?.PurchaseRequestItems ?? [])
                .SelectMany(item => item.Quotations)
                .Where(quotation => purchaseOrder?.SupplierId == null || quotation.SupplierId == purchaseOrder.SupplierId)
                .GroupBy(quotation => quotation.PurchaseRequestItemId)
                .ToDictionary(group => group.Key, group => group.First());

            var unconvertedLines = new List<UnconvertedEntryLine>(activeOrderItems.Count);

            foreach (var orderItem in activeOrderItems)
            {
                var product = orderItem.Product;

                if (product is null || product.DeletedAt != null)
                {
                    return _errorManager.ThrowBadRequest<InventoryEntryDto>(
                        "Uno de los ítems de la orden de compra no tiene un producto válido asociado.",
                        "ERP:PURCHASE_ORDER_ITEM_WITHOUT_PRODUCT");
                }

                if (product.ProductUsageType != ProductUsageType.Operational)
                {
                    return _errorManager.ThrowBadRequest<InventoryEntryDto>(
                        $"El producto '{product.ProductName ?? product.Code}' no es operativo y no puede dar entrada a inventario.",
                        "ERP:NON_OPERATIONAL_PRODUCT");
                }

                if (orderItem.Quantity <= 0)
                {
                    return _errorManager.ThrowBadRequest<InventoryEntryDto>(
                        $"La cantidad del producto '{product.ProductName ?? product.Code}' debe ser mayor a cero.",
                        "ERP:INVALID_ITEM_QUANTITY");
                }

                Quotation? acceptedQuote = null;
                if (orderItem.PurchaseRequestItemId.HasValue)
                {
                    acceptedQuotationsByRequestItemId.TryGetValue(orderItem.PurchaseRequestItemId.Value, out acceptedQuote);
                }

                var originalUnitCost = orderItem.UnitPrice;
                if (originalUnitCost <= 0 && acceptedQuote is not null)
                {
                    originalUnitCost = acceptedQuote.PriceUnit;
                }

                if (originalUnitCost < 0)
                {
                    return _errorManager.ThrowBadRequest<InventoryEntryDto>(
                        $"El costo unitario del producto '{product.ProductName ?? product.Code}' no puede ser negativo.",
                        "ERP:INVALID_ITEM_UNIT_COST");
                }

                var designatedCostCenter = product.CostCenter ?? purchaseRequest?.CostCenter;

                if (designatedCostCenter is null || !designatedCostCenter.IsActive || designatedCostCenter.DeletedAt != null)
                {
                    return _errorManager.ThrowBadRequest<InventoryEntryDto>(
                        $"El producto '{product.ProductName ?? product.Code}' no tiene un centro de costo activo asociado.",
                        "ERP:PRODUCT_WITHOUT_COST_CENTER");
                }

                var itemCurrency = ResolveItemCurrency(acceptedQuote, product, purchaseOrder?.SupplierId);

                unconvertedLines.Add(new UnconvertedEntryLine(
                    orderItem,
                    product,
                    designatedCostCenter,
                    acceptedQuote,
                    orderItem.Quantity,
                    originalUnitCost,
                    itemCurrency));
            }

            decimal? usdExchangeRate = null;
            DateOnly? exchangeRateDate = null;

            if (unconvertedLines.Any(line => line.OriginalCurrency == Currency.USD))
            {
                var exchangeRateResult = await exchangeRateService.GetCurrentAsync(cancellationToken);

                if (!exchangeRateResult.Success ||
                    exchangeRateResult.Rate is null ||
                    exchangeRateResult.Rate.Value <= 0m)
                {
                    return _errorManager.ThrowBadRequest<InventoryEntryDto>(
                        "No fue posible obtener la tasa de cambio oficial actual para convertir los ítems en dólares (USD).",
                        "ERP:EXCHANGE_RATE_UNAVAILABLE");
                }

                usdExchangeRate = exchangeRateResult.Rate.Value;
                exchangeRateDate = exchangeRateResult.Rate.Date;
            }

            var resolvedLines = unconvertedLines
                .Select(line =>
                {
                    if (line.OriginalCurrency == Currency.USD)
                    {
                        var convertedCostNio = Math.Round(
                            line.OriginalUnitCost * usdExchangeRate!.Value,
                            2,
                            MidpointRounding.AwayFromZero);

                        return new ResolvedEntryLine(
                            line.OrderItem,
                            line.Product,
                            line.CostCenter,
                            line.AcceptedQuotation,
                            line.IncomingQuantity,
                            line.OriginalUnitCost,
                            line.OriginalCurrency,
                            convertedCostNio,
                            usdExchangeRate);
                    }

                    return new ResolvedEntryLine(
                        line.OrderItem,
                        line.Product,
                        line.CostCenter,
                        line.AcceptedQuotation,
                        line.IncomingQuantity,
                        line.OriginalUnitCost,
                        line.OriginalCurrency,
                        line.OriginalUnitCost,
                        null);
                })
                .ToList();

            var productIds = resolvedLines.Select(line => line.Product.Id).Distinct().ToList();
            var costCenterIds = resolvedLines.Select(line => line.CostCenter.Id).Distinct().ToList();

            var existingStocks = await _unitOfWork.ProductStocks.Entities
                .Where(stock =>
                    productIds.Contains(stock.ProductId) &&
                    costCenterIds.Contains(stock.CostCenterId) &&
                    stock.DeletedAt == null)
                .ToListAsync(cancellationToken);

            var stocksByKey = existingStocks
                .GroupBy(stock => (stock.ProductId, stock.CostCenterId))
                .ToDictionary(group => group.Key, group => group.First());

            // Pre-validar límites de precisión numérica (ya en córdobas) antes de subir archivos a S3
            var simulatedBalances = stocksByKey.ToDictionary(
                pair => pair.Key,
                pair => (Quantity: pair.Value.AvailableQuantity, AverageCost: pair.Value.WeightedAverageCost));

            foreach (var line in resolvedLines)
            {
                var key = (line.Product.Id, line.CostCenter.Id);
                simulatedBalances.TryGetValue(key, out var current);

                var previewCost = weightedAverageCostService.Calculate(
                    current.Quantity,
                    current.AverageCost,
                    line.IncomingQuantity,
                    line.IncomingUnitCostNio);

                if (previewCost.NewQuantity > MaxStockQuantityPrecision)
                {
                    return _errorManager.ThrowBadRequest<InventoryEntryDto>(
                        $"La cantidad resultante en stock del producto '{line.Product.ProductName ?? line.Product.Code}' excede el límite permitido ({MaxStockQuantityPrecision:N2}).",
                        "ERP:STOCK_QUANTITY_OVERFLOW");
                }

                if (previewCost.NewAverageCost > MaxStockAverageCostPrecision)
                {
                    return _errorManager.ThrowBadRequest<InventoryEntryDto>(
                        $"El costo promedio ponderado resultante del producto '{line.Product.ProductName ?? line.Product.Code}' excede el límite permitido ({MaxStockAverageCostPrecision:N2}).",
                        "ERP:STOCK_AVERAGE_COST_OVERFLOW");
                }

                simulatedBalances[key] = (previewCost.NewQuantity, previewCost.NewAverageCost);
            }

            var evidenceImages = new List<EntryEvidenceImage>(request.EvidenceImagesBase64.Count);

            foreach (var image in request.EvidenceImagesBase64)
            {
                var imageUrl = await s3StorageService.UploadImageAsync(
                    "Warehouse",
                    "InventoryEntries",
                    image,
                    cancellationToken);

                evidenceImages.Add(new EntryEvidenceImage
                {
                    ImageId = Guid.NewGuid(),
                    ImageUrl = imageUrl
                });
            }

            var localNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, NicaraguaTimeZone);
            var transactionDate = DateOnly.FromDateTime(localNow);
            var transactionTime = TimeOnly.FromDateTime(localNow);

            var supplierName = purchaseOrder?.Supplier?.SuppliersLegalName
                ?? purchaseOrder?.Supplier?.CommercialName;

            var additionalItems = new List<PurchaseOrderEntryAdditionalItem>(resolvedLines.Count);

            foreach (var line in resolvedLines)
            {
                var stockKey = (line.Product.Id, line.CostCenter.Id);
                stocksByKey.TryGetValue(stockKey, out var productStock);

                var previousQuantity = productStock?.AvailableQuantity ?? 0m;
                var previousAverageCost = productStock?.WeightedAverageCost ?? 0m;

                var weightedCost = weightedAverageCostService.Calculate(
                    previousQuantity,
                    previousAverageCost,
                    line.IncomingQuantity,
                    line.IncomingUnitCostNio);

                if (productStock is null)
                {
                    productStock = new ProductStock
                    {
                        Id = Guid.NewGuid(),
                        IsActive = true,
                        MinimumStock = 0m,
                        AvailableQuantity = weightedCost.NewQuantity,
                        WeightedAverageCost = weightedCost.NewAverageCost,
                        Status = ResolveStockStatus(weightedCost.NewQuantity, 0m),
                        UnitMeasureId = line.Product.UnitMeasureId,
                        ProductId = line.Product.Id,
                        CostCenterId = line.CostCenter.Id
                    };

                    await _unitOfWork.ProductStocks.RegisterProductStock(productStock);
                    stocksByKey[stockKey] = productStock;
                }
                else
                {
                    productStock.IsActive = true;
                    productStock.AvailableQuantity = weightedCost.NewQuantity;
                    productStock.WeightedAverageCost = weightedCost.NewAverageCost;
                    productStock.Status = ResolveStockStatus(productStock.AvailableQuantity, productStock.MinimumStock);
                }

                var workAreaId = line.CostCenter.WorkAreaId != Guid.Empty
                    ? line.CostCenter.WorkAreaId
                    : inventoryEntry.WorkAreaId;

                var kardex = KardexMapper.ToEntryKardexEntity(
                    line.Product,
                    line.IncomingQuantity,
                    line.IncomingUnitCostNio,
                    weightedCost,
                    request.UserId,
                    workAreaId,
                    line.CostCenter.Id,
                    transactionDate,
                    transactionTime,
                    inventoryEntry.Id);

                await _unitOfWork.Kardex.RegisterKardexMovement(kardex);

                additionalItems.Add(new PurchaseOrderEntryAdditionalItem
                {
                    PurchaseOrderItemId = line.OrderItem.Id,
                    PurchaseRequestItemId = line.OrderItem.PurchaseRequestItemId,
                    QuotationId = line.AcceptedQuotation?.Id,
                    ProductId = line.Product.Id,
                    ProductName = line.Product.ProductName,
                    ProductCode = line.Product.Code,
                    Quantity = line.OrderItem.Quantity,
                    UnitPrice = kardex.UnitCost,
                    OriginalCurrency = line.OriginalCurrency,
                    OriginalUnitPrice = Math.Round(line.OriginalUnitCost, 2, MidpointRounding.AwayFromZero),
                    ExchangeRateApplied = line.ExchangeRateApplied,
                    UnitMeasureId = line.Product.UnitMeasureId,
                    UnitMeasureName = line.Product.UnitMeasure?.Name,
                    UnitMeasureSymbol = line.Product.UnitMeasure?.Symbol,
                    SupplierId = purchaseOrder?.SupplierId,
                    SupplierName = supplierName,
                    CostCenterId = line.CostCenter.Id,
                    CostCenterName = line.CostCenter.CostCenterName,
                    CostCenterCode = line.CostCenter.CostCenterCode,
                    CostCenterDescription = line.CostCenter.Description,
                    CostCenterCoilCode = line.CostCenter.CoilCode,
                });
            }

            var additionalData = DeserializeAdditionalData(inventoryEntry.AdditionalData);
            additionalData.PurchaseOrderId = purchaseOrder?.Id ?? inventoryEntry.PurchaseOrderId;
            additionalData.SupplierId = purchaseOrder?.SupplierId ?? additionalData.SupplierId;
            additionalData.SupplierName = supplierName ?? additionalData.SupplierName;
            additionalData.ExchangeRateApplied = usdExchangeRate;
            additionalData.ExchangeRateDate = exchangeRateDate;
            additionalData.EvidenceImages.Clear();
            additionalData.EvidenceImages.AddRange(evidenceImages);
            additionalData.Items = additionalItems;

            inventoryEntry.Observations = string.IsNullOrWhiteSpace(request.Observations)
                ? inventoryEntry.Observations
                : request.Observations.Trim();
            inventoryEntry.InvoiceNumber = request.InvoiceNumber.Trim();
            inventoryEntry.InvoiceDate = request.InvoiceDate;
            inventoryEntry.AdditionalData = JsonSerializer.Serialize(additionalData, JsonManager.SnakeCaseOptions);
            inventoryEntry.EntryStatus = EntryStatus.ApprovedEntry;

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return mapper.Map<InventoryEntryDto>(inventoryEntry);
        }

        private async Task<InventoryEntryDto> RegisterReturnInventoryEntryAsync(
            InventoryEntry inventoryEntry,
            RegisterInventoryEntryCommand request,
            CancellationToken cancellationToken)
        {
            var inventoryReturn = inventoryEntry.InventoryReturn;
            if (inventoryReturn is null || inventoryReturn.DeletedAt != null)
            {
                return _errorManager.ThrowBadRequest<InventoryEntryDto>(
                    "La entrada de devolución no tiene una devolución asociada válida.",
                    "ERP:INVENTORY_RETURN_NOT_FOUND");
            }

            var activeItems = inventoryReturn.Items
                .Where(item => item.DeletedAt == null && item.ReturnedQuantity > 0)
                .ToList();

            if (activeItems.Count == 0)
            {
                return _errorManager.ThrowBadRequest<InventoryEntryDto>(
                    "La devolución asociada no tiene ítems activos para registrar la entrada.",
                    "ERP:INVENTORY_ENTRY_WITHOUT_ITEMS");
            }

            var evidenceImages = new List<EntryEvidenceImage>(request.EvidenceImagesBase64.Count);
            foreach (var image in request.EvidenceImagesBase64.Where(img => !string.IsNullOrWhiteSpace(img)))
            {
                var imageUrl = await s3StorageService.UploadImageAsync(
                    "Warehouse",
                    "InventoryEntries",
                    image,
                    cancellationToken);

                evidenceImages.Add(new EntryEvidenceImage
                {
                    ImageId = Guid.NewGuid(),
                    ImageUrl = imageUrl
                });
            }

            var nowUtc = DateTime.UtcNow;
            var localNow = NicaraguaTime.Now();
            var additionalItems = new List<PurchaseOrderEntryAdditionalItem>(activeItems.Count);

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
                        k.CostCenterId == inventoryReturn.CostCenterId)
                    .OrderByDescending(k => k.CreatedAt)
                    .ThenByDescending(k => k.TransactionDate)
                    .ThenByDescending(k => k.TransactionTime)
                    .Select(k => new { k.AverageCost, k.UnitCost })
                    .FirstOrDefaultAsync(cancellationToken);

                var unitCost = latestKardex is { AverageCost: > 0m }
                    ? latestKardex.AverageCost
                    : latestKardex is { UnitCost: > 0m }
                        ? latestKardex.UnitCost
                        : (previousCost > 0m ? previousCost : item.UnitCost);

                item.UnitCost = unitCost;

                var newTotalUnits = previousUnits + returnQty;
                // Una devolución reingresa al último costo promedio vigente y no altera el costo promedio.
                var newAverageCost = unitCost;

                var returnInputTotal = Math.Round(returnQty * unitCost, 2, MidpointRounding.AwayFromZero);
                var returnKardexTotal = Math.Round(newTotalUnits * newAverageCost, 2, MidpointRounding.AwayFromZero);

                var kardex = new Kardex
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
                    WorkAreaId = inventoryReturn.WorkAreaId,
                    CostCenterId = inventoryReturn.CostCenterId,
                    InventoryEntryId = inventoryEntry.Id,
                    InventoryOutputId = inventoryReturn.InventoryOutputRequest?.InventoryOutput?.Id
                };

                await _unitOfWork.Kardex.RegisterKardexMovement(kardex);

                stock.AvailableQuantity = newTotalUnits;
                stock.WeightedAverageCost = newAverageCost;

                if (stock.AvailableQuantity <= 0)
                    stock.Status = ProductStockStatus.Empty;
                else if (stock.AvailableQuantity <= stock.MinimumStock)
                    stock.Status = ProductStockStatus.LowBalance;
                else
                    stock.Status = ProductStockStatus.Stable;

                await _unitOfWork.ProductStocks.UpdateAsync(stock);

                additionalItems.Add(new PurchaseOrderEntryAdditionalItem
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
                    CostCenterId = inventoryReturn.CostCenterId,
                    CostCenterName = inventoryReturn.CostCenter?.CostCenterName,
                    CostCenterCode = inventoryReturn.CostCenter?.CostCenterCode,
                    CostCenterDescription = inventoryReturn.CostCenter?.Description,
                    CostCenterCoilCode = inventoryReturn.CostCenter?.CoilCode
                });
            }

            var additionalData = DeserializeAdditionalData(inventoryEntry.AdditionalData);
            if (evidenceImages.Count > 0)
            {
                additionalData.EvidenceImages.AddRange(evidenceImages);
            }
            additionalData.Items = additionalItems;

            inventoryEntry.Observations = string.IsNullOrWhiteSpace(request.Observations)
                ? inventoryEntry.Observations
                : request.Observations.Trim();
            inventoryEntry.InvoiceNumber = string.IsNullOrWhiteSpace(request.InvoiceNumber)
                ? null
                : request.InvoiceNumber.Trim();
            inventoryEntry.InvoiceDate = request.InvoiceDate;
            inventoryEntry.AdditionalData = JsonSerializer.Serialize(additionalData, JsonManager.SnakeCaseOptions);
            inventoryEntry.EntryStatus = EntryStatus.ApprovedEntry;

            inventoryReturn.Status = InventoryReturnStatus.Completed;
            inventoryReturn.ResolutionType ??= InventoryReturnResolutionType.ReturnToStock;
            inventoryReturn.ResolutionNotes = string.IsNullOrWhiteSpace(request.Observations)
                ? inventoryReturn.ResolutionNotes
                : request.Observations.Trim();
            inventoryReturn.ReceivedByUserId ??= request.UserId;
            inventoryReturn.ReceivedAt ??= nowUtc;
            inventoryReturn.ResolvedByUserId = request.UserId;
            inventoryReturn.ResolvedAt = nowUtc;

            await _unitOfWork.InventoryReturns.UpdateAsync(inventoryReturn);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return mapper.Map<InventoryEntryDto>(inventoryEntry);
        }

        private async Task<InventoryEntryDto> RegisterAdjustmentInventoryEntryAsync(
            InventoryEntry inventoryEntry,
            RegisterInventoryEntryCommand request,
            CancellationToken cancellationToken)
        {
            var adjustment = await _unitOfWork.InventoryAdjustmentRequests.Entities
                .Include(adj => adj.CostCenter)
                .Include(adj => adj.ProductStock)
                    .ThenInclude(ps => ps.Product)
                .Include(adj => adj.ProductStock)
                    .ThenInclude(ps => ps.UnitMeasure)
                .Where(adj => adj.InventoryEntryId == inventoryEntry.Id && adj.DeletedAt == null)
                .FirstOrDefaultAsync(cancellationToken);

            if (adjustment is null)
            {
                return _errorManager.ThrowBadRequest<InventoryEntryDto>(
                    "La entrada por ajuste no tiene una solicitud de ajuste de inventario asociada.",
                    "ERP:INVENTORY_ADJUSTMENT_NOT_FOUND");
            }

            var stock = adjustment.ProductStock;
            if (stock is null)
            {
                return _errorManager.ThrowBadRequest<InventoryEntryDto>(
                    "El stock asociado al ajuste de inventario no fue encontrado.",
                    "ERP:PRODUCT_STOCK_NOT_FOUND");
            }

            var evidenceImages = new List<EntryEvidenceImage>(request.EvidenceImagesBase64.Count);
            foreach (var image in request.EvidenceImagesBase64.Where(img => !string.IsNullOrWhiteSpace(img)))
            {
                var imageUrl = await s3StorageService.UploadImageAsync(
                    "Warehouse",
                    "InventoryEntries",
                    image,
                    cancellationToken);

                evidenceImages.Add(new EntryEvidenceImage
                {
                    ImageId = Guid.NewGuid(),
                    ImageUrl = imageUrl
                });
            }

            var localNow = NicaraguaTime.Now();
            var previousUnits = Math.Round(stock.AvailableQuantity, 3, MidpointRounding.AwayFromZero);
            var adjustmentQty = Math.Round(adjustment.AdjustmentQuantity, 3, MidpointRounding.AwayFromZero);

            var latestKardex = await _unitOfWork.Kardex.Entities
                .AsNoTracking()
                .Where(k =>
                    k.DeletedAt == null &&
                    k.ProductId == stock.ProductId &&
                    k.CostCenterId == adjustment.CostCenterId)
                .OrderByDescending(k => k.CreatedAt)
                .ThenByDescending(k => k.TransactionDate)
                .ThenByDescending(k => k.TransactionTime)
                .Select(k => new { k.AverageCost, k.UnitCost })
                .FirstOrDefaultAsync(cancellationToken);

            var resolvedCost = latestKardex is { AverageCost: > 0m }
                ? latestKardex.AverageCost
                : latestKardex is { UnitCost: > 0m }
                    ? latestKardex.UnitCost
                    : (stock.WeightedAverageCost > 0m ? stock.WeightedAverageCost : adjustment.UnitCost);

            var unitCost = Math.Round(resolvedCost, 2, MidpointRounding.AwayFromZero);
            var newTotalUnits = Math.Round(previousUnits + adjustmentQty, 3, MidpointRounding.AwayFromZero);
            var inputTotal = Math.Round(adjustmentQty * unitCost, 2, MidpointRounding.AwayFromZero);
            var kardexTotal = Math.Round(newTotalUnits * unitCost, 2, MidpointRounding.AwayFromZero);

            var kardexType = stock.Product?.ProductUsageType == ProductUsageType.Administrative
                ? KardexType.Administrative
                : KardexType.Operational;

            var kardex = new Kardex
            {
                Id = Guid.NewGuid(),
                KardexType = kardexType,
                ReferenceType = ReferenceType.None,
                MovementType = KardexMovementType.AdjustmentEntry,
                Units = adjustmentQty,
                UnitCost = unitCost,
                TotalInput = inputTotal,
                TotalOutput = 0m,
                TotalUnits = newTotalUnits,
                AverageCost = unitCost,
                TotalKardex = kardexTotal,
                TransactionDate = DateOnly.FromDateTime(localNow),
                TransactionTime = TimeOnly.FromDateTime(localNow),
                ProductId = stock.ProductId,
                MovementByUserId = request.UserId,
                WorkAreaId = adjustment.WorkAreaId,
                CostCenterId = adjustment.CostCenterId,
                InventoryEntryId = inventoryEntry.Id
            };

            await _unitOfWork.Kardex.RegisterKardexMovement(kardex);

            stock.AvailableQuantity = newTotalUnits;
            stock.WeightedAverageCost = unitCost;
            stock.Status = ResolveStockStatus(newTotalUnits, stock.MinimumStock);
            await _unitOfWork.ProductStocks.UpdateAsync(stock);

            var additionalData = DeserializeAdditionalData(inventoryEntry.AdditionalData);
            additionalData.ProcessedByUserId ??= adjustment.RequestedByUserId;
            if (evidenceImages.Count > 0)
            {
                additionalData.EvidenceImages.AddRange(evidenceImages);
            }
            additionalData.Items =
            [
                new PurchaseOrderEntryAdditionalItem
                {
                    ProductId = stock.ProductId,
                    ProductName = stock.Product?.ProductName,
                    ProductCode = stock.Product?.Code,
                    Quantity = adjustmentQty,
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
            ];

            inventoryEntry.Observations = string.IsNullOrWhiteSpace(request.Observations)
                ? inventoryEntry.Observations
                : request.Observations.Trim();
            inventoryEntry.InvoiceNumber = string.IsNullOrWhiteSpace(request.InvoiceNumber)
                ? null
                : request.InvoiceNumber.Trim();
            inventoryEntry.InvoiceDate = request.InvoiceDate;
            inventoryEntry.AdditionalData = JsonSerializer.Serialize(additionalData, JsonManager.SnakeCaseOptions);
            inventoryEntry.EntryStatus = EntryStatus.ApprovedEntry;

            adjustment.KardexId = kardex.Id;

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return mapper.Map<InventoryEntryDto>(inventoryEntry);
        }

        private static Currency ResolveItemCurrency(
            Quotation? acceptedQuotation,
            Product product,
            Guid? supplierId)
        {
            if (acceptedQuotation?.SupplierProduct is not null)
            {
                return acceptedQuotation.SupplierProduct.Currency;
            }

            if (supplierId.HasValue)
            {
                var supplierLink = product.SupplierProducts?
                    .FirstOrDefault(sp => sp.SupplierId == supplierId.Value && sp.IsActive && sp.DeletedAt == null);

                if (supplierLink is not null)
                {
                    return supplierLink.Currency;
                }
            }

            return Currency.NIO;
        }

        private static PurchaseOrderEntryAdditionalData DeserializeAdditionalData(string? json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return new PurchaseOrderEntryAdditionalData();
            }

            try
            {
                return JsonSerializer.Deserialize<PurchaseOrderEntryAdditionalData>(json, JsonManager.SnakeCaseOptions)
                    ?? new PurchaseOrderEntryAdditionalData();
            }
            catch (JsonException)
            {
                return new PurchaseOrderEntryAdditionalData();
            }
        }

        private static ProductStockStatus ResolveStockStatus(decimal availableQuantity, decimal minimumStock)
        {
            if (availableQuantity <= 0m)
            {
                return ProductStockStatus.Empty;
            }

            return availableQuantity <= minimumStock
                ? ProductStockStatus.LowBalance
                : ProductStockStatus.Stable;
        }
    }
}
