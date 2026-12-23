using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Warehouse.Api.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Dtos.Operational;
using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Queries.Operational;
using ERP.Core.Warehouse.Api.Application.Helpers;

namespace ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Handlers.Operational
{
    public class GetAssignmentsHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager, IMapper _mapper) : BaseValidatorHandler<GetAssignmentsQuery, PagedResponse<AssignmentOperationalDto>>(_unitOfWork, _errorManager)
    {
        private const int LatestRecordsLimit = LatestRecordsHelper.DefaultLimit;

        public override async Task<PagedResponse<AssignmentOperationalDto>> Handle(GetAssignmentsQuery request, CancellationToken cancellationToken)
        {
            var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);
            if (!access.IsSuccess) { return access.ErrorResponse!; }

            var pageNumber = request.PageNumber <= 0 ? 1 : request.PageNumber;
            var pageSize = request.PageSize <= 0 ? 10 : request.PageSize;

            var assignmentsQuery = _unitOfWork.AssignmentOperationals.Entities
                .Where(ao => ao.IsActive && ao.DeletedAt == null)
                .Where(ao => ao.OperationalOrder.CompanyId == request.CompanyId)
                .Include(ao => ao.AssignmentMerchandises.Where(m => m.IsActive && m.DeletedAt == null))
                    .ThenInclude(m => m.Merchandise)
                .Include(ao => ao.AssignmentMerchandises.Where(m => m.IsActive && m.DeletedAt == null))
                    .ThenInclude(m => m.Collaborators.Where(c => c.IsActive && c.DeletedAt == null))
                .Include(ao => ao.OperationalOrder)
                    .ThenInclude(po => po.Reception)
                .Include(ao => ao.OperationalOrderConsignee)
                    .ThenInclude(c => c!.Customer)
                .AsSplitQuery()
                .AsNoTracking();

            if (request.Status.HasValue) {assignmentsQuery = assignmentsQuery.Where(ao => ao.Status == request.Status);}

            if (request.OperationalOrderId.HasValue) {assignmentsQuery = assignmentsQuery.Where(ao => ao.OperationalOrderId == request.OperationalOrderId);}

            if (!string.IsNullOrWhiteSpace(request.DocumentNumber))
            {
                var documentNumber = request.DocumentNumber;
                assignmentsQuery = assignmentsQuery.Where(ao => ao.OperationalOrder.DocumentNumber != null && ao.OperationalOrder.DocumentNumber.Contains(documentNumber));
            }

            if (request.CustomerId.HasValue)
            {
                var customerId = request.CustomerId.Value;
                assignmentsQuery = assignmentsQuery.Where(ao => ao.OperationalOrderConsignee != null && ao.OperationalOrderConsignee.CustomerId == customerId);
            }

            if (!string.IsNullOrWhiteSpace(request.ReceptionCode))
            {
                var receptionCode = request.ReceptionCode;
                assignmentsQuery = assignmentsQuery.Where(ao => ao.OperationalOrder.Reception != null && ao.OperationalOrder.Reception.ReceptionCode != null && ao.OperationalOrder.Reception.ReceptionCode.Contains(receptionCode));
            }

            if (!string.IsNullOrWhiteSpace(request.PoCode))
            {
                var poCode = request.PoCode;
                assignmentsQuery = assignmentsQuery.Where(ao => ao.OperationalOrder.PoCode != null && ao.OperationalOrder.PoCode.Contains(poCode));
            }

            var hasUnlimitedFilter =
                request.OperationalOrderId.HasValue ||
                request.CustomerId.HasValue ||
                !string.IsNullOrWhiteSpace(request.DocumentNumber) ||
                !string.IsNullOrWhiteSpace(request.PoCode) ||
                !string.IsNullOrWhiteSpace(request.ReceptionCode);

            assignmentsQuery = await LatestRecordsHelper.ApplyAsync(
                assignmentsQuery, hasUnlimitedFilter, LatestRecordsLimit, cancellationToken);

            var totalRecords = await assignmentsQuery.CountAsync(cancellationToken);

            var assignments = await assignmentsQuery
                .OrderBy(ao => ao.Status == AssignmentOperationalStatus.None ? 0 : ao.Status == AssignmentOperationalStatus.Pending ? 1 : 2)
                .ThenByDescending(ao => ao.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            var assignmentsMapped = _mapper.Map<List<AssignmentOperationalDto>>(assignments);

            return new PagedResponse<AssignmentOperationalDto>(
                assignmentsMapped,
                pageNumber,
                pageSize,
                totalRecords
            );
        }
    }
}