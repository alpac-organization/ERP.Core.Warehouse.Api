using System.Text.Json;
using AutoMapper;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;
using ERP.Core.Application.Commons.Utils;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Bases;
using ERP.Core.Database.Domain.Entities.Catalogs;
using ERP.Core.Database.Domain.Entities.Shopping;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Helpers.Purchasing.Interfaces;
using ERP.Core.Warehouse.Api.Application.Helpers.Purchasing.Services;
using ERP.Core.Warehouse.Api.Application.Features.PurchaseOrders.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.PurchaseOrders.v1.Queries;
using ERP.Core.Warehouse.Api.Application.Features.PurchaseRequests.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.PurchaseOrders.v1.Handlers
{
    public class GetPurchaseOrderDetailsHandler(
        IUnitOfWork _unitOfWork,
        IErrorManager _errorManager,
        IMapper _mapper,
        IPurchaseRequestVisibilityService _visibilityService
        )
        : BaseValidatorHandler<GetPurchaseOrderDetailsQuery, PurchaseOrderDetailsDto>(_unitOfWork, _errorManager)
    {
        public override async Task<PurchaseOrderDetailsDto> Handle(GetPurchaseOrderDetailsQuery request, CancellationToken cancellationToken)
        {
            var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);

            if (!access.IsSuccess)
            {
                return access.ErrorResponse!;
            }

            var profileCompanyId = access.Profile!.CompanyId;

            var query = _unitOfWork.PurchaseOrders.Entities
                .Include(order => order.Supplier)
                .Include(order => order.SentByUser)
                    .ThenInclude(user => user.Profiles
                        .Where(profile => profile.CompanyId == profileCompanyId)
                        .Take(1))
                    .ThenInclude(profile => profile.WorkArea)
                
                .Include(order => order.ReviewedByUser)
                    .ThenInclude(user => user!.Profiles
                        .Where(profile => profile.CompanyId == profileCompanyId)
                        .Take(1))
                    .ThenInclude(profile => profile.WorkArea)
                
                .Include(order => order.PurchaseOrderItems)
                    .ThenInclude(item => item.PurchaseRequestItem)
                        .ThenInclude(pri => pri.Product)
                            .ThenInclude(product => product.CostCenter)
                .Include(order => order.PurchaseOrderItems)
                    .ThenInclude(item => item.PurchaseRequestItem)
                        .ThenInclude(pri => pri.Product)
                            .ThenInclude(product => product.UnitMeasure)

                .Include(order => order.PurchaseRequest)
                    .ThenInclude(pr => pr.RegistrationUser)
                .Include(order => order.PurchaseRequest)
                    .ThenInclude(pr => pr.UserRevision)
                .Include(order => order.PurchaseRequest)
                    .ThenInclude(pr => pr.AccountingReview)
                        .ThenInclude(review => review!.ReviewedByUser)
                .Include(order => order.PurchaseRequest)
                    .ThenInclude(pr => pr.ManagementReview)
                        .ThenInclude(review => review!.ReviewedByUser)
                .Include(order => order.PurchaseRequest)
                    .ThenInclude(pr => pr.ManagementReview)
                        .ThenInclude(review => review!.SentByUser)
                .Include(order => order.InventoryEntry)
                .Include(order => order.PurchaseRequest)
                    .ThenInclude(pr => pr.PurchaseRequestItems)
                        .ThenInclude(item => item.Quotations.Where(quotation =>
                            quotation.IsActive &&
                            quotation.DeletedAt == null &&
                            quotation.IsAcceptedForPurchase))
                            .ThenInclude(quotation => quotation.Supplier)

                .AsNoTracking()
                .AsSplitQuery()
                .Where(order => order.Id == request.PurchaseOrderId);

            if (access.Role?.RoleType == RoleType.Administrator)
            {
                query = query.Where(order => order.PurchaseRequest.Branch.CompanyId == request.CompanyId);
            }
            else
            {
                var visibleRequestIds = _visibilityService.Apply(
                        _unitOfWork.PurchaseRequests.Entities,
                        access.Role?.RoleType,
                        request.UserId,
                        access.Profile?.AreaId,
                        access.Profile?.CostCenterId,
                        access.Profile?.BranchId)
                    .Select(pr => pr.Id);

                query = query.Where(order => visibleRequestIds.Contains(order.PurchaseRequestId));
            }

            var purchaseOrder = await query.FirstOrDefaultAsync(cancellationToken);

            if (purchaseOrder is null)
            {
                return _errorManager.ThrowBadRequest<PurchaseOrderDetailsDto>("No se encontro la orden de compra", "ERP:NOT_FOUND");
            }

            var mapped = _mapper.Map<PurchaseOrderDetailsDto>(purchaseOrder);
            mapped.Items = BuildItems(purchaseOrder);

            if (purchaseOrder.Status != PurchaseOrderStatus.Pending)
            {
                mapped.ProcessedAt = purchaseOrder.InventoryEntry?.CreatedAt
                    ?? purchaseOrder.CreatedAt;

                if (!string.IsNullOrWhiteSpace(purchaseOrder.InventoryEntry?.AdditionalData))
                {
                    try
                    {
                        var additional = JsonSerializer.Deserialize<PurchaseOrderEntryAdditionalData>(
                            purchaseOrder.InventoryEntry.AdditionalData,
                            JsonManager.SnakeCaseOptions);

                        if (additional?.ProcessedByUserId is Guid processedByUserId)
                        {
                            var processedByUser = await _unitOfWork.Users.Entities
                                .AsNoTracking()
                                .Where(u => u.Id == processedByUserId)
                                .FirstOrDefaultAsync(cancellationToken);

                            if (processedByUser is not null)
                            {
                                mapped.ProcessedByUserInformation = _mapper.Map<UserInformation>(processedByUser);
                            }
                            else if (!string.IsNullOrWhiteSpace(additional.ProcessedByUserName))
                            {
                                mapped.ProcessedByUserInformation = new UserInformation
                                {
                                    UserId = processedByUserId,
                                    Fullname = additional.ProcessedByUserName
                                };
                            }
                        }
                    }
                    catch (JsonException)
                    {
                        // Ignore malformed additional_data JSON
                    }
                }
            }

            return mapped;
        }

        private List<PurchaseOrderDetailItemDto> BuildItems(PurchaseOrder purchaseOrder)
        {
            var acceptedQuotations = purchaseOrder.PurchaseRequest.PurchaseRequestItems
                .SelectMany(item => item.Quotations)
                .Where(quotation => quotation.SupplierId == purchaseOrder.SupplierId)
                .GroupBy(quotation => quotation.PurchaseRequestItemId)
                .ToDictionary(group => group.Key, group => group.First());

            return purchaseOrder.PurchaseOrderItems
                .Where(orderItem => orderItem.DeletedAt == null)
                .Select(orderItem =>
                {
                    var product = orderItem.PurchaseRequestItem?.Product;
                    return new PurchaseOrderDetailItemDto
                    {
                        PurchaseOrderItemId = orderItem.Id,
                        PurchaseRequestItemId = orderItem.PurchaseRequestItemId,
                        ProductId = product?.Id ?? Guid.Empty,
                        ProductName = product?.ProductName,
                        ProductCode = product?.Code,
                        UnitMeasureName = product?.UnitMeasure?.Name,
                        UnitMeasureSymbol = product?.UnitMeasure?.Symbol,
                        CostCenterInformation = MapCostCenter(product?.CostCenter),
                        Quantity = orderItem.Quantity,
                        UnitPrice = orderItem.UnitPrice,
                        Quotation = ResolveQuotation(orderItem, acceptedQuotations)
                    };
                })
                .ToList();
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
                Description = costCenter.Description,
                CostCenterName = costCenter.CostCenterName,
                CoilCode = costCenter.CoilCode,
                CostCenterCode = costCenter.CostCenterCode
            };
        }

        private PurchaseOrderDetailQuotationDto? ResolveQuotation(
            PurchaseOrderItem orderItem,
            IReadOnlyDictionary<Guid, Quotation> acceptedQuotations)
        {
            if (!acceptedQuotations.TryGetValue(orderItem.PurchaseRequestItemId, out var quotation))
            {
                return null;
            }

            return new PurchaseOrderDetailQuotationDto
            {
                QuotationId = quotation.Id,
                IsAcceptedForPurchase = quotation.IsAcceptedForPurchase,
                PriceUnit = quotation.PriceUnit,
                PriceTotal = quotation.PriceTotal,
                PaymentMethodType = quotation.PaymentMethodType,
                ProformaNumber = QuotationAttachmentReader.Read(quotation.AdditionalData).ProformaNumber,
                SupplierId = quotation.SupplierId,
                SupplierInformation = quotation.Supplier is null
                    ? new SupplierInformation()
                    : _mapper.Map<SupplierInformation>(quotation.Supplier)
            };
        }
    }
}
