using MediatR;

using Microsoft.EntityFrameworkCore;
using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Database.Domain.Entities.Operations;
using ERP.Core.Warehouse.Api.Application.Helpers.Assignments;
using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Commands.Operational;

namespace ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Handlers.Operational;

public class UpdateAssignmentHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager) : BaseValidatorHandler<UpdateAssignmentCommand, Unit>(_unitOfWork, _errorManager)
{
    public override async Task<Unit> Handle(UpdateAssignmentCommand request, CancellationToken cancellationToken)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);

        if (!access.IsSuccess)
        {
            return access.ErrorResponse!;
        }

        var assignment = await _unitOfWork.AssignmentOperationals.Entities
            .Include(ao => ao.AssignmentMerchandises)
            .Where(assignment => assignment.Id == request.AssignmentId)
            .Where(assignment => assignment.OperationalOrderId == request.OperationalOrderId)
            .Include(assignment => assignment.OperationalOrder)
            .FirstOrDefaultAsync(cancellationToken);

        if (assignment == null)
        {
            return _errorManager.ThrowNotFound<Unit>("La asignación no existe", "ERP:NOT_FOUND_ASSIGNMENT");
        }

        // Tomar la primera línea de mercadería (flujo actual: 1 asignación = 1 mercadería)
        var merchandise = assignment.AssignmentMerchandises.FirstOrDefault();
        if (merchandise is null)
        {
            merchandise = new AssignmentMerchandise
            {
                Id = Guid.NewGuid(),
                IsActive = true,
                AssignmentOperationalId = assignment.Id,
                Status = AssignmentOperationalStatus.Pending,
                AdditionalData = "{}"
            };
            await _unitOfWork.AssignmentMerchandises.RegisterAssignmentMerchandise(merchandise);
            assignment.AssignmentMerchandises.Add(merchandise);
        }

        if (request.WarehouseId.HasValue)
        {
            merchandise.WarehouseId = request.WarehouseId.Value;
        }

        if (request?.MerchandiseId is not null)
            merchandise.MerchandiseId = request.MerchandiseId;
        if (request?.MerchandisePresentationId is not null)
            merchandise.MerchandisePresentationId = request.MerchandisePresentationId;
        merchandise.Observations = request?.Observations ?? merchandise.Observations;
        merchandise.MerchandiseDescription = request?.MerchandiseDescription ?? merchandise.MerchandiseDescription;

        var isOperationalOrderInfoComplete = AssignmentCompletenessHelper.IsOperationalOrderInfoComplete(assignment.OperationalOrder);

        if (isOperationalOrderInfoComplete && assignment.OperationalOrder.Status == OperationalOrderStatus.PendingDocument)
        {
            assignment.OperationalOrder.Status = OperationalOrderStatus.Assignment;
            await _unitOfWork.OperationalOrders.UpdateAsync(assignment.OperationalOrder);
        }

        AssignmentCompletenessHelper.RecomputeStatuses(assignment, isOperationalOrderInfoComplete);

        await _unitOfWork.AssignmentMerchandises.UpdateAsync(merchandise);
        await _unitOfWork.AssignmentOperationals.UpdateAsync(assignment);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
