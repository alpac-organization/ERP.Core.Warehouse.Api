using MediatR;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Warehouse.Api.Application.Helpers.Assignments;
using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Commands.Task;

using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

namespace ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Handlers.Task;

public class StartTaskHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager)
    : BaseValidatorHandler<StartTaskCommand, Unit>(_unitOfWork, _errorManager)
{
    public override async Task<Unit> Handle(StartTaskCommand request, CancellationToken ct)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode, ct);
        if (!access.IsSuccess) return access.ErrorResponse!;

        var assignment = await AssignmentOperationalFinder.FindActiveByOrderAsync(
            _unitOfWork, request.AssignmentId, request.OperationalOrderId, ct);

        if (assignment is null)
            return _errorManager.ThrowNotFound<Unit>("No se encontró la asignación solicitada.",
                "ERP:ASSIGNMENT_NOT_FOUND");

        if (assignment.Status == AssignmentOperationalStatus.InProgress)
            return _errorManager.ThrowBadRequest<Unit>("La operación ya está en proceso/ejecución.",
                "ERP:ASSIGNMENT_IN_PROGRESS");

        if (assignment.Status is not (AssignmentOperationalStatus.Pending or AssignmentOperationalStatus.AsignCompleted))
            return _errorManager.ThrowBadRequest<Unit>("La asignación no está pendiente para iniciar la tarea.",
                "ERP:ASSIGNMENT_NOT_PENDING");

        assignment.Status = AssignmentOperationalStatus.InProgress;

        await _unitOfWork.AssignmentOperationals.UpdateAsync(assignment);
        await _unitOfWork.SaveChangesAsync(ct);

        return Unit.Value;
    }
}