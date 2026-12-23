using MediatR;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Commands.Operational;

namespace ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Handlers.Operational
{
    public class DeleteAssignmentHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager) : BaseValidatorHandler<DeleteAssignmentCommand, Unit>(_unitOfWork, _errorManager)
    {
        public override async Task<Unit> Handle(DeleteAssignmentCommand request, CancellationToken cancellationToken)
        {
            var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);

            if (!access.IsSuccess) {return access.ErrorResponse!;}

            if (access.Role?.RoleType == RoleType.Supervisor)
            {return _errorManager.ThrowUnauthorized<Unit>(
                "No tienes acceso a realizar esta acción", "ERP:INVALID_ACCESS");}

            var assignment = await _unitOfWork.AssignmentOperationals.Entities
                .Include(a => a.OperationalOrder)
                .Include(a => a.AssignmentMerchandises)
                    .ThenInclude(m => m.Collaborators)
                .Include(a => a.AssignmentMerchandises)
                    .ThenInclude(m => m.StockPlacements)
                .Include(a => a.AssignmentMerchandises)
                    .ThenInclude(m => m.Codes)
                .FirstOrDefaultAsync(a => a.Id == request.AssignmentId, cancellationToken);

            if (assignment is null || !assignment.IsActive || assignment.DeletedAt != null)
            {
                return _errorManager.ThrowNotFound<Unit>(
                    "La asignación no existe", "ERP:NOT_FOUND_ASSIGNMENT");
            }

            if (assignment.OperationalOrderId != request.OperationalOrderId)
            {
                return _errorManager.ThrowBadRequest<Unit>(
                    "La asignacion operativa no pertenece a la orden operativa indicada",
                    "ERP:ASSIGNMENT_OPERATIONAL_ORDER_MISMATCH");
            }

            if (assignment.OperationalOrder.CompanyId != request.CompanyId)
            {
                return _errorManager.ThrowForbidden<Unit>(
                    "No tienes acceso a la asignación seleccionada", "ERP:ASSIGNMENT_OPERATIONAL_COMPANY_MISMATCH");
            }

            var hasAdvanced = assignment.Status is AssignmentOperationalStatus.InProgress
                or AssignmentOperationalStatus.OnHold
                or AssignmentOperationalStatus.Downloaded
                or AssignmentOperationalStatus.AsignCompleted
                or AssignmentOperationalStatus.SentToStorage
                || assignment.AssignmentMerchandises.Any(m =>
                    m.Status is AssignmentOperationalStatus.InProgress
                    or AssignmentOperationalStatus.OnHold
                    or AssignmentOperationalStatus.Downloaded
                    or AssignmentOperationalStatus.AsignCompleted
                    or AssignmentOperationalStatus.SentToStorage
                    || m.StockPlacements.Count > 0
                    || m.Codes.Count > 0);

            if (hasAdvanced)
            {
                return _errorManager.ThrowBadRequest<Unit>(
                    "No se puede eliminar la asignación porque ya avanzó en el flujo operativo",
                    "ERP:ASSIGNMENT_ALREADY_IN_PROGRESS");
            }

            var now = DateTime.UtcNow;

            foreach (var merchandise in assignment.AssignmentMerchandises)
            {
                merchandise.IsActive = false;
                merchandise.DeletedAt = now;

                foreach (var collaborator in merchandise.Collaborators)
                {
                    collaborator.IsActive = false;
                    collaborator.DeletedAt = now;
                }
            }

            assignment.IsActive = false;
            assignment.DeletedAt = now;

            await _unitOfWork.AssignmentOperationals.UpdateAsync(assignment);

            var hasActiveAssignments = await _unitOfWork.AssignmentOperationals.Entities
                .AsNoTracking()
                .AnyAsync(a => a.OperationalOrderId == request.OperationalOrderId
                    && a.Id != request.AssignmentId
                    && a.IsActive
                    && a.DeletedAt == null, cancellationToken);

            if (!hasActiveAssignments && assignment.OperationalOrder.HasAssignmentOperationalActive)
            {
                assignment.OperationalOrder.HasAssignmentOperationalActive = false;
                await _unitOfWork.OperationalOrders.UpdateAsync(assignment.OperationalOrder);
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return Unit.Value;
        }
    }
}