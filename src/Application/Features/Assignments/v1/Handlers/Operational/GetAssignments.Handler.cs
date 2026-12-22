using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Dtos.Operational;
using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Queries.Operational;

namespace ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Handlers.Operational
{
    public class GetAssignmentsHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager, IMapper _mapper) : BaseValidatorHandler<GetAssignmentsQuery, PagedResponse<AssignmentOperationalDto>>(_unitOfWork, _errorManager)
    {
        public override async Task<PagedResponse<AssignmentOperationalDto>> Handle(GetAssignmentsQuery request, CancellationToken cancellationToken)
        {
            var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);
            if (!access.IsSuccess){return access.ErrorResponse!;}

            var assignmentsQuery = _unitOfWork.AssignmentOperationals.Entities
                .Where(ao => ao.IsActive)
                .Include(ao => ao.AssignmentMerchandises)
                    .ThenInclude(m => m.Merchandise)
                .Include(ao => ao.AssignmentMerchandises)
                    .ThenInclude(m => m.Collaborators)
                .Include(ao => ao.OperationalOrder)
                    .ThenInclude(po => po.Reception)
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

            var totalRecords = await assignmentsQuery.CountAsync(cancellationToken);

            var assignments = await assignmentsQuery
                .OrderByDescending(ao => ao.CreatedAt)
                .Skip((request.PageNumber - 1) * request.PageSize)
                .Take(request.PageSize)
                .ToListAsync(cancellationToken);

            var assignmentsMapped = _mapper.Map<List<AssignmentOperationalDto>>(assignments);

            return new PagedResponse<AssignmentOperationalDto>(
                assignmentsMapped,
                request.PageNumber,
                request.PageSize,
                totalRecords
            );
        }
    }
}