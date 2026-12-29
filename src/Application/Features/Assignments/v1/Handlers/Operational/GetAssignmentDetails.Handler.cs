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
                return access.ErrorResponse!;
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
                        .ThenInclude(e => e!.EquipmentType)
                .Include(ao => ao.AssignmentMerchandises)
                    .ThenInclude(m => m.Equipment)
                        .ThenInclude(e => e!.FuelTypes)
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

            if (assignment == null || !assignment.IsActive || assignment.DeletedAt != null)
            {
                return _errorManager.ThrowNotFound<AssignmentOperationalDetailsDto>("La asignación no existe", "ERP:NOT_FOUND_ASSIGNMENT");
            }

            if (assignment.OperationalOrderId != request.OperationalOrderId)
            {
        return _errorManager.ThrowBadRequest<AssignmentOperationalDetailsDto>(
                    "La asignacion operativa no pertenece a la orden operativa indicada",
                    "ERP:ASSIGNMENT_OPERATIONAL_ORDER_MISMATCH");
            }

            if (assignment.OperationalOrder.CompanyId != request.CompanyId)
            {
                return _errorManager.ThrowForbidden<AssignmentOperationalDetailsDto>(
                    "No tienes acceso a la asignacion operativa seleccionada",
                    "ERP:ASSIGNMENT_OPERATIONAL_COMPANY_MISMATCH");
            }

            var receptionId = assignment.OperationalOrder.ReceptionId;

            var otherAssignments = await _unitOfWork.AssignmentOperationals.Entities
                .Include(ao => ao.OperationalOrder)
                    .ThenInclude(po => po.Reception)
                .Include(ao => ao.OperationalOrderConsignee)
                    .ThenInclude(c => c!.Customer)
                .Where(ao => ao.IsActive && ao.DeletedAt == null)
                .Where(ao => ao.Id != request.AssignmentId)
                .Where(ao => ao.OperationalOrder.ReceptionId == receptionId
                             && ao.OperationalOrder.CompanyId == request.CompanyId)
                .OrderBy(ao => ao.CreatedAt)
                .AsSplitQuery()
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            var result = _mapper.Map<AssignmentOperationalDetailsDto>(assignment);
            result.OtherReceptionAssignments = _mapper.Map<List<ReceptionAssignmentShortcutDto>>(otherAssignments);

            return result;
        }
    }
}