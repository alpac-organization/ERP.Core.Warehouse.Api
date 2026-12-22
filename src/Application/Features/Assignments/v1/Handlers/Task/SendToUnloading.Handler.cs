using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Commands.Task;

namespace ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Handlers.Task;

public class SendToUnloadingHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager, ILogger<SendToUnloadingHandler> _logger)
    : BaseValidatorHandler<SendToUnloadingCommand, Unit>(_unitOfWork, _errorManager)
{
    public override async Task<Unit> Handle(SendToUnloadingCommand request, CancellationToken ct)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode, ct);
        if (!access.IsSuccess) return access.ErrorResponse!;

        var assignment = await _unitOfWork.AssignmentOperationals.Entities
            .Include(a => a.AssignmentMerchandises)
            .Include(a => a.OperationalOrder)
            .Where(a => a.Id == request.AssignmentId && a.OperationalOrderId == request.OperationalOrderId)
            .Where(a => a.IsActive && a.DeletedAt == null)
            .FirstOrDefaultAsync(ct);

        if (assignment is null)
            return _errorManager.ThrowNotFound<Unit>("No se encontró la asignación solicitada.",
                "ERP:ASSIGNMENT_NOT_FOUND");

        if (assignment.OperationalOrder.CompanyId != request.CompanyId)
            return _errorManager.ThrowForbidden<Unit>(
                "No tienes acceso a la asignación seleccionada", "ERP:ASSIGNMENT_OPERATIONAL_COMPANY_MISMATCH");

        if (!assignment.HasCollaboratorsAssigned)
            return _errorManager.ThrowBadRequest<Unit>("No es posible continuar: la asignación no tiene colaboradores asignados.",
                "ERP:ASSIGNMENT_HAS_NO_COLLABORATORS");

        if (!assignment.HasEquipmentAssigned)
            return _errorManager.ThrowBadRequest<Unit>("No es posible continuar: la asignación no tiene maquinaria asignada.",
                "ERP:ASSIGNMENT_HAS_NO_MACHINERY");

        if (string.IsNullOrEmpty(assignment.Observations))
            return _errorManager.ThrowBadRequest<Unit>("No es posible continuar: la asignación no tiene instrucciones en el campo \"Observaciones\".",
                "ERP:ASSIGNMENT_HAS_NO_OBSERVATIONS");

        var receptionId = assignment.OperationalOrder.ReceptionId;

        var receptionAssignments = await _unitOfWork.AssignmentOperationals.Entities
            .Include(a => a.AssignmentMerchandises)
            .Include(a => a.OperationalOrder)
            .Where(a => a.IsActive && a.DeletedAt == null)
            .Where(a => a.OperationalOrder.ReceptionId == receptionId
                        && a.OperationalOrder.CompanyId == request.CompanyId)
            .ToListAsync(ct);

        var notReady = receptionAssignments
            .FirstOrDefault(a => !a.HasCollaboratorsAssigned || !a.HasEquipmentAssigned
                                 || string.IsNullOrWhiteSpace(a.Observations));

        if (notReady is not null)
            return _errorManager.ThrowBadRequest<Unit>(
                "No es posible enviar a descarga: existen asignaciones de la misma recepción que aún no están listas (faltan colaboradores, maquinaria u observaciones).",
                "ERP:ASSIGNMENT_RECEPTION_NOT_READY");

        _logger.LogInformation("📤 Enviando a Bodega...");

        foreach (var item in receptionAssignments)
        {
            item.Status = AssignmentOperationalStatus.SentToStorage;

            foreach (var merchandise in item.AssignmentMerchandises.Where(m => m.IsActive && m.DeletedAt == null))
            {
                merchandise.Status = AssignmentOperationalStatus.SentToStorage;
            }

            await _unitOfWork.AssignmentOperationals.UpdateAsync(item);
        }

        await _unitOfWork.SaveChangesAsync(ct);

        _logger.LogInformation("📬 Se ha enviado a Bodega");

        return Unit.Value;
    }
}
