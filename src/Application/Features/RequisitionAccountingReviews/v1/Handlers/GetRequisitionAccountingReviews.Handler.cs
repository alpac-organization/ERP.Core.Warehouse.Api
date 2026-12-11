using AutoMapper;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Helpers.Purchasing.Interfaces;
using ERP.Core.Warehouse.Api.Application.Features.RequisitionAccountingReviews.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.RequisitionAccountingReviews.v1.Queries;

namespace ERP.Core.Warehouse.Api.Application.Features.RequisitionAccountingReviews.v1.Handlers
{
    public class GetRequisitionAccountingReviewsHandler(
        IUnitOfWork _unitOfWork,
        IErrorManager _errorManager,
        IMapper _mapper,
        IPurchaseRequestVisibilityService _visibilityService)
        : BaseValidatorHandler<GetRequisitionAccountingReviewsQuery, PagedResponse<PurchaseRequestsReviewedAccountingDto>>(_unitOfWork, _errorManager)
    {
        public override async Task<PagedResponse<PurchaseRequestsReviewedAccountingDto>> Handle(GetRequisitionAccountingReviewsQuery request, CancellationToken cancellationToken)
        {
            var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);

            if (!access.IsSuccess)
            {
                return access.ErrorResponse!;
            }

            var profileCompanyId = access.Profile!.CompanyId;

            var visibleRequestIds = _visibilityService.Apply(
                    _unitOfWork.PurchaseRequests.Entities,
                    access.Role?.RoleType,
                    request.UserId,
                    access.Profile?.AreaId,
                    access.Profile?.CostCenterId,
                    access.Profile?.BranchId)
                .Select(pr => pr.Id);

            var reviewsQuery = _unitOfWork.PurchaseRequestsReviewedAccounting.Entities
                .Where(rev => rev.DeletedAt == null)
                .Include(rev => rev.PurchaseRequest)
                .Include(rev => rev.SentByUser)
                    .ThenInclude(rev => rev.Profiles
                        .Where(profile => profile.CompanyId == profileCompanyId)
                        .Take(1)
                    )
                    .ThenInclude(profile => profile.WorkArea)
                .Include(rev => rev.ReviewedByUser)
                    .ThenInclude(rev => rev!.Profiles
                        .Where(profile => profile.CompanyId == profileCompanyId)
                        .Take(1)
                    )
                    .ThenInclude(profile => profile.WorkArea)
                .Include(rev => rev.PurchaseRequest)
                    .ThenInclude(purs => purs.CostCenter)
                .Where(rev => rev.PurchaseRequest.Branch.Company.Id == request.CompanyId)
                .Where(rev => visibleRequestIds.Contains(rev.PurchaseRequestId))
                .AsNoTracking();

            if (request.BranchId.HasValue)
            {
                reviewsQuery = reviewsQuery
                    .Where(rev => rev.PurchaseRequest.BranchId == request.BranchId);
            }

            if (request.AreaId.HasValue)
            {
                reviewsQuery = reviewsQuery
                    .Where(rev => rev.SentByUser.Profiles
                        .Any(profile => profile.CompanyId == request.CompanyId
                                    && profile.AreaId == request.AreaId));
            }

            if (request.Status.HasValue)
            {
                reviewsQuery = reviewsQuery
                    .Where(rev => rev.Status == request.Status);
            }

            if (!string.IsNullOrWhiteSpace(request.Code))
            {
                var trimmedCode = request.Code.Trim().ToLower();
                reviewsQuery = reviewsQuery
                    .Where(rev => rev.PurchaseRequest.Code != null && rev.PurchaseRequest.Code.ToLower().Contains(trimmedCode));
            }

            if (request.PriorityLevel.HasValue)
            {
                reviewsQuery = reviewsQuery
                    .Where(rev => rev.PurchaseRequest.PriorityLevel == request.PriorityLevel.Value);
            }

            if (request.RequestType.HasValue)
            {
                reviewsQuery = reviewsQuery
                    .Where(rev => rev.PurchaseRequest.RequestType == request.RequestType.Value);
            }

            var totalRecords = await reviewsQuery.CountAsync(cancellationToken);

            var reviews = await reviewsQuery
                .OrderByDescending(rev => rev.CreatedAt)
                .Skip((request.PageNumber - 1) * request.PageSize)
                .Take(request.PageSize)
                .ToListAsync(cancellationToken);

            var reviewsMapped = _mapper.Map<List<PurchaseRequestsReviewedAccountingDto>>(reviews);

            return new PagedResponse<PurchaseRequestsReviewedAccountingDto>(
                reviewsMapped,
                request.PageNumber,
                request.PageSize,
                totalRecords
            );
        }
    }
}
