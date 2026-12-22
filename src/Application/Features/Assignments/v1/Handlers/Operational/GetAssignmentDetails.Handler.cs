using AutoMapper;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Dtos.Operational;
using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Queries.Operational;

using ERP.Core.Application.Commons.Interfaces;

namespace ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Handlers.Operational
{
    public class GetAssignmentDetailsHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager, IMapper _mapper) : BaseValidatorHandler<GetAssignmentDetailsQuery, AssignmentOperationalDetailsDto>(_unitOfWork, _errorManager)
    {
        public override async Task<AssignmentOperationalDetailsDto> Handle(GetAssignmentDetailsQuery request, CancellationToken cancellationToken)
        {
            var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);

            if (!access.IsSuccess)
            {
                return _errorManager.ThrowNotFound<AssignmentOperationalDetailsDto>("No se encontró la asignación", "ERP:NOT_FOUND");
            }

            if (access.Role?.RoleType == RoleType.Supervisor)
            {
                return _errorManager.ThrowUnauthorized<AssignmentOperationalDetailsDto>("No tienes acceso a realizar esta acción", "ERP:INVALID_ACCESS");
            }

            var assignment = await _unitOfWork.AssignmentOperationals.Entities
                .Include(ao => ao.AssignmentMerchandises)
                    .ThenInclude(m => m.Merchandise)
                .Include(ao => ao.AssignmentMerchandises)
                    .ThenInclude(m => m.MerchandisePresentation)
                .Include(ao => ao.AssignmentMerchandises)
                    .ThenInclude(m => m.Warehouse)
                .Include(ao => ao.AssignmentMerchandises)
                    .ThenInclude(m => m.Equipment)
                .Include(ao => ao.AssignmentMerchandises)
                    .ThenInclude(m => m.Collaborators)
                        .ThenInclude(c => c.Collaborator)
                .Include(ao => ao.AssignmentMerchandises)
                    .ThenInclude(m => m.StockPlacements)
                        .ThenInclude(sp => sp.Section)
                .Include(ao => ao.AssignmentMerchandises)
                    .ThenInclude(m => m.StockPlacements)
                        .ThenInclude(sp => sp.LotPosition)
                .Include(ao => ao.AssignmentMerchandises)
                    .ThenInclude(m => m.StockPlacements)
                        .ThenInclude(sp => sp.RackPosition)
                .Include(ao => ao.AssignmentMerchandises)
                    .ThenInclude(m => m.Codes)
                .Include(ao => ao.OperationalOrder)
                    .ThenInclude(po => po.Reception)
                .Include(ao => ao.OperationalOrderConsignee)
                    .ThenInclude(c => c!.Customer)
                .AsSplitQuery()
                .AsNoTracking()
                .FirstOrDefaultAsync(ao => ao.Id == request.AssignmentId, cancellationToken);

            if (assignment == null)
            {
                return _errorManager.ThrowNotFound<AssignmentOperationalDetailsDto>("La asignación no existe", "ERP:NOT_FOUND_ASSIGNMENT");
            }
            
            return _mapper.Map<AssignmentOperationalDetailsDto>(assignment);
        }
    }
}