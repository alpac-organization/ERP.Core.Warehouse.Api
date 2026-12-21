using MediatR;

using Microsoft.EntityFrameworkCore;
using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Handlers.Operational
{
    public class UpdateAssignmentHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager) : BaseValidatorHandler<UpdateAssignmentCommand, Unit>(_unitOfWork, _errorManager)
    {
        public override async Task<Unit> Handle(UpdateAssignmentCommand request, CancellationToken cancellationToken)
        {
            var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);

            if (!access.IsSuccess)
            {
                return access.ErrorResponse!;
            }

            if (access.Role?.RoleType == RoleType.Supervisor)
            {
                return _errorManager.ThrowUnauthorized<Unit>("No tienes acceso a realizar esta acción", "ERP:INVALID_ACCESS");
            }

            var assignment = await _unitOfWork.AssignmentOperationals.Entities
                .Where(assignment => assignment.Id == request.AssignmentId)
                .Where(assignment => assignment.OperationalOrderId == request.OperationalOrderId)
                .Include(assignment => assignment.OperationalOrder)
                .FirstOrDefaultAsync(cancellationToken);


            if (assignment == null)
            {
                return _errorManager.ThrowNotFound<Unit>("La asignación no existe", "ERP:NOT_FOUND_ASSIGNMENT");
            }

            if (request.WarehouseId.HasValue)
            {
                assignment.WarehouseId = request.WarehouseId.Value;
            }

            assignment.DestinationType = request?.DestinationType ?? assignment.DestinationType;

            if (request?.MerchandiseId is not null)
                assignment.MerchandiseId = request.MerchandiseId;
            if (request?.MerchandisePresentationId is not null)
                assignment.MerchandisePresentationId = request.MerchandisePresentationId;
            assignment.Observations = request?.Observations ?? assignment.Observations;
            assignment.MerchandiseDescription = request?.MerchandiseDescription ?? assignment.MerchandiseDescription;

            if (request?.OutsourcedCrewCount is > 0)
            {
                assignment.OutsourcedCrewCount = request?.OutsourcedCrewCount;
                assignment.HasOutsourcedCrew = true;
            }

            if (!string.IsNullOrWhiteSpace(request?.OutsourcedMachinerySupplier))
            {
                assignment.OutsourcedMachinerySupplier = request?.OutsourcedMachinerySupplier;
                assignment.HasOutsourcedMachinery = true;
            }

            if (
                assignment.MerchandiseId is null &&
                string.IsNullOrEmpty(assignment.MerchandiseDescription)
            )
            {
                assignment.HasMerchandiseDescription = true;
            }

            if (assignment.OperationalOrder.Status == OperationalOrderStatus.PendingDocument)
            {
                assignment.OperationalOrder.Status = OperationalOrderStatus.Assignment;
                await _unitOfWork.OperationalOrders.UpdateAsync(assignment.OperationalOrder);
            }

            await _unitOfWork.AssignmentOperationals.UpdateAsync(assignment);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return Unit.Value;
        }
    }
}