using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;
using ERP.Core.Application.Commons.Utils;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Inventory;
using ERP.Core.Database.Domain.Entities.Shopping;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Services;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Helpers.Purchasing.Interfaces;
using ERP.Core.Warehouse.Api.Application.Features.PurchaseOrders.v1.Commands;
using ERP.Core.Warehouse.Api.Application.Features.PurchaseOrders.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.PurchaseOrders.v1.Handlers
{
    public partial class ConfirmPurchaseOrderHandler(
        IUnitOfWork unitOfWork,
        IErrorManager errorManager,
        IPurchaseTaxService purchaseTaxService,
        ICodeGenerator codeGenerator)
        : BaseValidatorHandler<ConfirmPurchaseOrderCommand, ConfirmPurchaseOrderResultDto>(unitOfWork, errorManager)
    {
        private sealed class ConfirmPurchaseOrderValidationException(string code, string message, bool isNotFound = false)
            : Exception(message)
        {
            public string ErrorCode { get; } = code;
            public bool IsNotFound { get; } = isNotFound;
        }

        [GeneratedRegex(@"^(.+?-\d+)(?:-\d{2,})?$", RegexOptions.Compiled)]
        private static partial Regex SubRequisitionBaseCodeRegex();

        public override async Task<ConfirmPurchaseOrderResultDto> Handle(
            ConfirmPurchaseOrderCommand request,
            CancellationToken cancellationToken)
        {
            var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);
            if (!access.IsSuccess)
            {
                return access.ErrorResponse!;
            }

            if (access.Role?.RoleType == RoleType.Supervisor)
            {
                return _errorManager.ThrowBadRequest<ConfirmPurchaseOrderResultDto>(
                    "No tienes permiso para procesar la orden de compra.",
                    "ERP:INVALID_ACCESS");
            }

            var requestedItemsById = new Dictionary<Guid, decimal>();
            foreach (var item in request.Items)
            {
                if (!requestedItemsById.TryAdd(item.PurchaseOrderItemId, item.Quantity))
                {
                    return _errorManager.ThrowBadRequest<ConfirmPurchaseOrderResultDto>(
                        "Hay ítems duplicados en la solicitud de procesamiento.",
                        "ERP:DUPLICATE_PURCHASE_ORDER_ITEMS");
                }
            }

            ConfirmPurchaseOrderResultDto? result = null;

            try
            {
                var rates = await purchaseTaxService.GetActiveRatesAsync(cancellationToken);

                await _unitOfWork.ExecuteWithUniqueCodeRetryAsync(async token =>
                {
                    var purchaseOrder = await _unitOfWork.PurchaseOrders.Entities
                        .AsSplitQuery()
                        .Include(order => order.Supplier)
                        .Include(order => order.PurchaseOrderItems.Where(item => item.DeletedAt == null))
                            .ThenInclude(item => item.PurchaseRequestItem)
                                .ThenInclude(pri => pri.Product)
                        .Include(order => order.PurchaseRequest)
                            .ThenInclude(pr => pr.Branch)
                        .Include(order => order.PurchaseRequest)
                            .ThenInclude(pr => pr.PurchaseRequestItems.Where(item => item.DeletedAt == null))
                                .ThenInclude(item => item.Quotations.Where(q => q.IsActive && q.DeletedAt == null && q.IsAcceptedForPurchase))
                                    .ThenInclude(q => q.Supplier)
                        .Where(order => order.Id == request.PurchaseOrderId)
                        .Where(order => order.IsActive && order.DeletedAt == null)
                        .Where(order => order.PurchaseRequest.Branch.CompanyId == request.CompanyId)
                        .FirstOrDefaultAsync(token);

                    if (purchaseOrder is null)
                    {
                        throw new ConfirmPurchaseOrderValidationException(
                            "ERP:PURCHASE_ORDER_NOT_FOUND",
                            "La orden de compra no fue encontrada.",
                            isNotFound: true);
                    }

                    if (purchaseOrder.Status != PurchaseOrderStatus.Pending)
                    {
                        throw new ConfirmPurchaseOrderValidationException(
                            "ERP:PURCHASE_ORDER_ALREADY_PROCESSED",
                            "La orden de compra ya fue procesada anteriormente.");
                    }

                    var parentRequest = purchaseOrder.PurchaseRequest;
                    if (parentRequest is null)
                    {
                        throw new ConfirmPurchaseOrderValidationException(
                            "ERP:PURCHASE_REQUEST_NOT_FOUND",
                            "La solicitud de compra asociada a la orden no fue encontrada.",
                            isNotFound: true);
                    }

                    var activeOrderItems = purchaseOrder.PurchaseOrderItems
                        .Where(item => item.DeletedAt == null)
                        .ToList();

                    if (activeOrderItems.Count == 0 ||
                        activeOrderItems.Any(item =>
                            item.PurchaseRequestItem?.Product is null ||
                            item.PurchaseRequestItem.Product.DeletedAt != null))
                    {
                        throw new ConfirmPurchaseOrderValidationException(
                            "ERP:INVALID_PURCHASE_ORDER_ITEMS",
                            "La orden de compra no contiene productos válidos para procesar.");
                    }

                    var activeOrderItemIds = activeOrderItems.Select(i => i.Id).ToHashSet();
                    if (requestedItemsById.Keys.Any(id => !activeOrderItemIds.Contains(id)))
                    {
                        throw new ConfirmPurchaseOrderValidationException(
                            "ERP:INVALID_PURCHASE_ORDER_ITEM",
                            "Uno o más ítems enviados no pertenecen a la orden de compra.");
                    }

                    var totalProcessedQuantity = 0m;
                    foreach (var orderItem in activeOrderItems)
                    {
                        var qty = requestedItemsById.GetValueOrDefault(orderItem.Id, 0m);
                        if (qty < 0m || qty > orderItem.Quantity)
                        {
                            throw new ConfirmPurchaseOrderValidationException(
                                "ERP:INVALID_PROCESSED_QUANTITY",
                                $"La cantidad a procesar para {orderItem.PurchaseRequestItem?.Product?.ProductName ?? "el producto"} debe estar entre 0 y {orderItem.Quantity:0.##}.");
                        }

                        totalProcessedQuantity += qty;
                    }

                    if (totalProcessedQuantity <= 0m)
                    {
                        throw new ConfirmPurchaseOrderValidationException(
                            "ERP:EMPTY_PROCESSED_QUANTITY",
                            "Debe procesar al menos un producto con cantidad mayor a cero.");
                    }

                    var nowUtc = DateTime.UtcNow;
                    var requestItemsById = parentRequest.PurchaseRequestItems
                        .Where(item => item.DeletedAt == null)
                        .ToDictionary(item => item.Id);

                    var remainingItems = new List<(PurchaseOrderItem OrderItem, PurchaseRequestItem? RequestItem, decimal RemainingQty)>();
                    var processedOrderItems = new List<PurchaseOrderItem>();

                    foreach (var orderItem in activeOrderItems)
                    {
                        var processedQty = requestedItemsById.GetValueOrDefault(orderItem.Id, 0m);
                        var remainingQty = orderItem.Quantity - processedQty;

                        if (processedQty > 0m)
                        {
                            processedOrderItems.Add(orderItem);
                        }

                        requestItemsById.TryGetValue(orderItem.PurchaseRequestItemId, out var requestItem);

                        var acceptedQuotation = requestItem?.Quotations
                            .FirstOrDefault(q =>
                                q.IsActive &&
                                q.DeletedAt == null &&
                                q.IsAcceptedForPurchase &&
                                (!purchaseOrder.SupplierId.HasValue || q.SupplierId == purchaseOrder.SupplierId));

                        if (remainingQty > 0m)
                        {
                            remainingItems.Add((orderItem, requestItem, remainingQty));

                            if (processedQty == 0m)
                            {
                                orderItem.DeletedAt = nowUtc;

                                if (requestItem is not null)
                                {
                                    var updatedReqQty = requestItem.Quantity - remainingQty;
                                    if (updatedReqQty <= 0m)
                                    {
                                        requestItem.DeletedAt = nowUtc;
                                        if (acceptedQuotation is not null)
                                        {
                                            acceptedQuotation.IsActive = false;
                                            acceptedQuotation.IsAcceptedForPurchase = false;
                                            acceptedQuotation.DeletedAt = nowUtc;
                                        }
                                    }
                                    else
                                    {
                                        requestItem.Quantity = updatedReqQty;
                                    }
                                }
                            }
                            else
                            {
                                orderItem.Quantity = processedQty;

                                if (requestItem is not null)
                                {
                                    requestItem.Quantity = Math.Max(0m, requestItem.Quantity - remainingQty);
                                }

                                if (acceptedQuotation is not null)
                                {
                                    var subtotal = Math.Round(processedQty * acceptedQuotation.PriceUnit, 2, MidpointRounding.AwayFromZero);
                                    var isTaxExempt = orderItem.PurchaseRequestItem?.Product?.IsTaxExempt ?? false;
                                    var constitutionType = acceptedQuotation.Supplier?.ConstitutionType
                                        ?? purchaseOrder.Supplier?.ConstitutionType;
                                    var iva = Math.Round(
                                        purchaseTaxService.CalculateIva(subtotal, isTaxExempt, rates, constitutionType),
                                        2,
                                        MidpointRounding.AwayFromZero);

                                    acceptedQuotation.PriceTotal = subtotal;
                                    acceptedQuotation.Iva = iva;
                                }
                            }
                        }
                    }

                    var requiresInventoryEntry =
                        parentRequest.RequestType == PurchaseRequestType.Requisition
                        && parentRequest.Destination == DestinationRequest.Operational
                        && processedOrderItems.Count > 0 &&
                        processedOrderItems.All(item =>
                            item.PurchaseRequestItem?.Product is not null &&
                            item.PurchaseRequestItem.Product.DeletedAt == null &&
                            item.PurchaseRequestItem.Product.ProductUsageType == ProductUsageType.Operational);

                    Guid? inventoryEntryId = null;
                    string? inventoryEntryCode = null;

                    if (requiresInventoryEntry)
                    {
                        var branchCode = (parentRequest.Branch?.BranchCode ?? string.Empty).ToUpperInvariant();
                        var (isCodeGenerated, generatedEntryCode) = await codeGenerator.GenerateCodeToInventoryPendingInputs(branchCode, token);

                        if (!isCodeGenerated || string.IsNullOrWhiteSpace(generatedEntryCode))
                        {
                            throw new ConfirmPurchaseOrderValidationException(
                                "ERP:INVENTORY_ENTRY_CODE_ERROR",
                                "Ocurrió un error al generar el código para la entrada de inventario.");
                        }

                        inventoryEntryCode = generatedEntryCode.ToUpperInvariant();
                        var inventoryEntryEntity = new InventoryEntry
                        {
                            Id = Guid.NewGuid(),
                            EntryType = EntryType.Buy,
                            EntryStatus = EntryStatus.PendingReview,
                            BranchId = parentRequest.BranchId,
                            WorkAreaId = parentRequest.AreaId,
                            PurchaseOrderId = purchaseOrder.Id,
                            Code = inventoryEntryCode,
                            AdditionalData = JsonSerializer.Serialize(
                                new PurchaseOrderEntryAdditionalData
                                {
                                    PurchaseOrderId = purchaseOrder.Id,
                                    ProcessedByUserId = access.User.Id,
                                    ProcessedByUserName = access.User.Fullname
                                },
                                JsonManager.SnakeCaseOptions)
                        };

                        await _unitOfWork.InventoryEntries.RegisterInventoryEntry(inventoryEntryEntity);
                        inventoryEntryId = inventoryEntryEntity.Id;
                        purchaseOrder.Status = PurchaseOrderStatus.Generated;
                    }
                    else
                    {
                        purchaseOrder.Status = PurchaseOrderStatus.Processed;
                    }

                    Guid? subRequestId = null;
                    string? subRequestCode = null;

                    if (remainingItems.Count > 0)
                    {
                        subRequestCode = await GenerateSubRequisitionCodeAsync(parentRequest.Code, token);

                        var baseConcept = $"Sub-requisición por saldo pendiente de {parentRequest.Code} (OC {purchaseOrder.Code})";
                        var fullConcept = string.IsNullOrWhiteSpace(parentRequest.Concept)
                            ? baseConcept
                            : $"{baseConcept} - {parentRequest.Concept.Trim()}";
                        if (fullConcept.Length > 1000)
                        {
                            fullConcept = fullConcept[..1000];
                        }

                        var subRequest = new PurchaseRequest
                        {
                            Id = Guid.NewGuid(),
                            Code = subRequestCode,
                            AreaId = parentRequest.AreaId,
                            BranchId = parentRequest.BranchId,
                            CostCenterId = parentRequest.CostCenterId,
                            RegisteredByUserId = parentRequest.RegisteredByUserId,
                            RequestType = parentRequest.RequestType,
                            Destination = parentRequest.Destination,
                            PriorityLevel = parentRequest.PriorityLevel,
                            Concept = fullConcept,
                            RequestStatus = PurchaseRequestStatus.Pending,
                            RequestDate = DateOnly.FromDateTime(NicaraguaTime.Now()),
                            IsActive = true,
                            UserRevisionId = null,
                            RevisionDate = null
                        };

                        await _unitOfWork.PurchaseRequests.RegisterPurchaseRequest(subRequest);

                        foreach (var (orderItem, origRequestItem, remainingQty) in remainingItems)
                        {
                            var subItem = new PurchaseRequestItem
                            {
                                Id = Guid.NewGuid(),
                                PurchaseRequestId = subRequest.Id,
                                ProductId = orderItem.PurchaseRequestItem?.ProductId ?? origRequestItem?.ProductId ?? Guid.Empty,
                                Quantity = remainingQty,
                                QuantityUnit = null,
                                HasQuotation = false,
                                Justification = origRequestItem?.Justification,
                                Description = origRequestItem?.Description,
                                AdditionalData = origRequestItem?.AdditionalData
                            };

                            await _unitOfWork.PurchaseRequestItems.RegisterPurchaseRequestItem(subItem);
                        }

                        subRequestId = subRequest.Id;
                    }

                    await _unitOfWork.SaveChangesAsync(token);

                    result = new ConfirmPurchaseOrderResultDto
                    {
                        PurchaseOrderId = purchaseOrder.Id,
                        PurchaseOrderCode = purchaseOrder.Code,
                        IsPartial = remainingItems.Count > 0,
                        SubPurchaseRequestId = subRequestId,
                        SubPurchaseRequestCode = subRequestCode,
                        InventoryEntryGenerated = requiresInventoryEntry,
                        InventoryEntryId = inventoryEntryId,
                        InventoryEntryCode = inventoryEntryCode
                    };
                }, cancellationToken);
            }
            catch (ConfirmPurchaseOrderValidationException ex)
            {
                return ex.IsNotFound
                    ? _errorManager.ThrowNotFound<ConfirmPurchaseOrderResultDto>(ex.Message, ex.ErrorCode)
                    : _errorManager.ThrowBadRequest<ConfirmPurchaseOrderResultDto>(ex.Message, ex.ErrorCode);
            }

            return result!;
        }

        private async Task<string> GenerateSubRequisitionCodeAsync(string? parentCode, CancellationToken cancellationToken)
        {
            var normalizedParent = (parentCode ?? string.Empty).Trim().ToUpperInvariant();
            var match = SubRequisitionBaseCodeRegex().Match(normalizedParent);
            var baseCode = match.Success ? match.Groups[1].Value : normalizedParent;
            var prefix = $"{baseCode}-";

            var existingCodes = await _unitOfWork.PurchaseRequests.Entities
                .AsNoTracking()
                .Where(pr => pr.Code != null && pr.Code.StartsWith(prefix))
                .Select(pr => pr.Code!)
                .ToListAsync(cancellationToken);

            var maxSuffix = 0;
            foreach (var code in existingCodes)
            {
                var suffixPart = code[prefix.Length..];
                if (int.TryParse(suffixPart, out var numericSuffix) && numericSuffix > maxSuffix)
                {
                    maxSuffix = numericSuffix;
                }
            }

            return $"{baseCode}-{(maxSuffix + 1):D2}";
        }
    }
}
