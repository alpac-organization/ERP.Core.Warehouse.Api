using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Domain.Entities.Operations;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.OperationalOrders.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.OperationalOrders.v1.Queries;

namespace ERP.Core.Warehouse.Api.Application.Features.OperationalOrders.v1.Handlers
{
    public class GetAvailableOperationalOrdersForAssignmentHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager, IMapper _mapper)
        : BaseValidatorHandler<GetAvailableOperationalOrdersForAssignmentQuery, PagedResponse<AvailableAssignmentOperationalOrderDto>>(_unitOfWork, _errorManager)
    {
        public override async Task<PagedResponse<AvailableAssignmentOperationalOrderDto>> Handle(GetAvailableOperationalOrdersForAssignmentQuery request, CancellationToken cancellationToken)
        {
            var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);

            if (!access.IsSuccess)
            {
                return access.ErrorResponse!;
            }

            var pageNumber = request.PageNumber <= 0 ? 1 : request.PageNumber;
            var pageSize = request.PageSize <= 0 ? 10 : request.PageSize;

            var operationalOrdersQuery = _unitOfWork.OperationalOrders.Entities
                .AsNoTracking()
                .Where(po => po.CompanyId == request.CompanyId
                    && po.DeletedAt == null
                    && po.CostCenter.BranchId == access.Profile.BranchId
                    && po.Consignees.Any(c => c.DeletedAt == null
                        && c.Customer != null
                        && c.Customer.IsActive
                        && c.Customer.DeletedAt == null
                        && !po.AssignmentOperationals.Any(a =>
                            a.OperationalOrderConsigneeId == c.Id
                            && a.IsActive
                            && a.DeletedAt == null)));

            if (!string.IsNullOrWhiteSpace(request.PoCode))
            {
                var poCode = request.PoCode.Trim();
                operationalOrdersQuery = operationalOrdersQuery.Where(po => po.PoCode != null && po.PoCode.Contains(poCode));
            }

            var totalRecords = await operationalOrdersQuery.CountAsync(cancellationToken);

            List<OperationalOrder> operationalOrders = await operationalOrdersQuery
                .Include(po => po.Reception)
                .Include(po => po.Consignees)
                    .ThenInclude(c => c.Customer)
                .Include(po => po.AssignmentOperationals)
                .AsSplitQuery()
                .OrderByDescending(po => po.Reception != null ? po.Reception.ReceptionCode : null)
                    .ThenByDescending(po => po.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            var data = _mapper.Map<List<AvailableAssignmentOperationalOrderDto>>(operationalOrders);

            return new PagedResponse<AvailableAssignmentOperationalOrderDto>(
                data,
                pageNumber,
                pageSize,
                totalRecords
            );
        }
    }
}
