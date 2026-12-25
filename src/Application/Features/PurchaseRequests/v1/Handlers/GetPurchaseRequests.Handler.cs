using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Warehouse.Api.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Shopping;

using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Helpers.Purchasing.Interfaces;
using ERP.Core.Warehouse.Api.Application.Helpers.Purchasing.Services;
using ERP.Core.Warehouse.Api.Application.Features.PurchaseRequests.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.PurchaseRequests.v1.Queries;

namespace ERP.Core.Warehouse.Api.Application.Features.PurchaseRequests.v1.Handlers
{
    public class GetPurchaseRequestsHandler(
        IUnitOfWork _unitOfWork,
        IErrorManager _errorManager,
        IMapper _mapper,
        IPurchaseRequestVisibilityService _visibilityService)
        : BaseValidatorHandler<GetPurchaseRequestsQuery, PagedResponse<PurchaseRequestDto>>(_unitOfWork, _errorManager)
    {
        public override async Task<PagedResponse<PurchaseRequestDto>> Handle(GetPurchaseRequestsQuery request, CancellationToken cancellationToken)
        {
            var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);

            if (!access.IsSuccess)
            {
                return access.ErrorResponse!;
            }

            var purchaseRequestsQuery = _unitOfWork.PurchaseRequests.Entities
                .Where(purs => purs.IsActive && purs.DeletedAt == null) 
                .Include(purs => purs.Branch)
                .Include(purs => purs.WorkArea)
                .Include(purs => purs.RegistrationUser)
                .Include(purs=> purs.AnnulledByUser)
                .Where(purs => purs.Branch.CompanyId == request.CompanyId)
                .AsNoTracking();

            purchaseRequestsQuery = _visibilityService.Apply(
                purchaseRequestsQuery,
                access.Role?.RoleType,
                request.UserId,
                access.Profile?.AreaId,
                access.Profile?.CostCenterId,
                access.Profile?.BranchId);

            purchaseRequestsQuery = ApplyRequestFilters(purchaseRequestsQuery, request, access);

            purchaseRequestsQuery = ApplyPeriodFilter(purchaseRequestsQuery, request);

            var totalRecords = await purchaseRequestsQuery.CountAsync(cancellationToken);

            var purchaseRequests = await purchaseRequestsQuery
                .OrderByDescending(purs => purs.CreatedAt)
                .Skip((request.PageNumber - 1) * request.PageSize)
                .Take(request.PageSize)
                .ToListAsync(cancellationToken);

            var purchaseRequestsMapped = _mapper.Map<List<PurchaseRequestDto>>(purchaseRequests);

            if (purchaseRequestsMapped.Count > 0)
            {
                var requestIds = purchaseRequestsMapped.Select(pr => pr.PurchaseRequestId).ToList();

                var itemSummaries = await _unitOfWork.PurchaseRequestItems.Entities
                    .AsNoTracking()
                    .Where(item => item.DeletedAt == null && requestIds.Contains(item.PurchaseRequestId))
                    .Select(item => new
                    {
                        item.PurchaseRequestId,
                        DistinctActiveSuppliers = item.Quotations
                            .Where(q => q.IsActive && q.DeletedAt == null)
                            .Select(q => q.SupplierId)
                            .Distinct()
                            .Count(),
                        HasAcceptedQuotation = item.Quotations
                            .Any(q => q.IsActive && q.DeletedAt == null && q.IsAcceptedForPurchase)
                    })
                    .ToListAsync(cancellationToken);

                var summaryByRequest = itemSummaries
                    .GroupBy(x => x.PurchaseRequestId)
                    .ToDictionary(g => g.Key, g => g.ToList());

                foreach (var dto in purchaseRequestsMapped)
                {
                    var minSuppliers = QuotationSupplierRules.GetMinRequiredSuppliers(dto.RequestType, dto.PriorityLevel);
                    dto.MinRequiredSuppliers = minSuppliers;

                    if (!summaryByRequest.TryGetValue(dto.PurchaseRequestId, out var items) || items.Count == 0)
                    {
                        dto.TotalItemsCount = 0;
                        dto.QuotedItemsCount = 0;
                        dto.AcceptedItemsCount = 0;
                        dto.QuotationProgressStatus = "Pending";
                        continue;
                    }

                    dto.TotalItemsCount = items.Count;
                    dto.QuotedItemsCount = items.Count(i => i.DistinctActiveSuppliers >= minSuppliers);
                    dto.AcceptedItemsCount = items.Count(i => i.HasAcceptedQuotation);

                    var anyQuotationStarted = items.Any(i => i.DistinctActiveSuppliers > 0);
                    dto.QuotationProgressStatus = dto.QuotedItemsCount >= dto.TotalItemsCount
                        ? "Completed"
                        : anyQuotationStarted
                            ? "InProgress"
                            : "Pending";
                }
            }

            return new PagedResponse<PurchaseRequestDto>(
                purchaseRequestsMapped,
                request.PageNumber,
                request.PageSize,
                totalRecords
            );
        }

        #region Filtros periodos
        private static IQueryable<PurchaseRequest> ApplyPeriodFilter(IQueryable<PurchaseRequest> query, GetPurchaseRequestsQuery request)
        {
            if (!request.Year.HasValue && !request.Month.HasValue)
            {
                return query;
            }

            var year = request.Year ?? DateTime.UtcNow.Year;
            var month = request.Month ?? DateTime.UtcNow.Month;

            var firstDayOfMonth = new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Utc);
            var firstDayOfNextMonth = firstDayOfMonth.AddMonths(1);

            return query
                .Where(pr => pr.CreatedAt >= firstDayOfMonth && pr.CreatedAt < firstDayOfNextMonth);
        }
        #endregion 

        #region Filtros de busqueda
        private static IQueryable<PurchaseRequest> ApplyRequestFilters(IQueryable<PurchaseRequest> query, GetPurchaseRequestsQuery request, AccessValidationResult<PagedResponse<PurchaseRequestDto>> access)
        {
            if (access.Role?.RoleType == RoleType.Administrator && request.AreaId.HasValue)
            {
                query = query
                    .Where(pr => pr.AreaId == request.AreaId);
            }

            if (request.Ownership.HasValue && access.Role?.RoleType != RoleType.Operator)
            {
                if (request.Ownership.Value == OwnershipFilter.Mine)
                {
                    query = query.Where(pr => pr.RegisteredByUserId == request.UserId);
                }
                else if (request.Ownership.Value == OwnershipFilter.Others)
                {
                    query = query.Where(pr => pr.RegisteredByUserId != request.UserId);
                }
            }
 
            if (request.PriorityLevel.HasValue)
            {
                query = query
                    .Where(pr => pr.PriorityLevel == request.PriorityLevel);
            }
 
            if (request.Destination.HasValue)
            {
                query = query
                    .Where(pr => pr.Destination == request.Destination);
            }
 
            if (!string.IsNullOrEmpty(request.Code))
            {
                query = query
                    .Where(pr => pr.Code == request.Code);
            }
 
            if (request.Status.HasValue)
            {
                query = query
                    .Where(pr => pr.RequestStatus == request.Status);
            }
 
            if (request.RequestType.HasValue)
            {
                query = query
                    .Where(pr => pr.RequestType == request.RequestType);
            }
 
            if (access.Role?.RoleType == RoleType.Administrator && request.BranchId.HasValue)
            {
                query = query
                    .Where(pr => pr.BranchId == request.BranchId);
            }

            if (request.CostCenterId.HasValue)
            {
                query = query
                    .Where(pr => pr.CostCenterId == request.CostCenterId);
            }
 
            return query;
        }
        #endregion
    }
    
}