using Microsoft.EntityFrameworkCore;
using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Features.ReceptionEntrance.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.ReceptionEntrance.v1.Handlers;

public class DeleteReceptionEntranceHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager)
    : BaseValidatorHandler<DeleteReceptionEntranceCommand, bool>(_unitOfWork, _errorManager)
{
    public override async Task<bool> Handle(DeleteReceptionEntranceCommand request, CancellationToken cancellationToken)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode, cancellationToken);

        if (!access.IsSuccess)
        {
            return access.ErrorResponse!;
        }

        if (access.Role?.RoleType is not (RoleType.Administrator or RoleType.Manager or RoleType.Supervisor))
        {
            return _errorManager.ThrowUnauthorized<bool>("No tienes acceso a realizar esta acción", "ERP:INVALID_ACCESS");
        }

        var receptionEntrance = await _unitOfWork.ReceptionEntrance.Entities
            .Where(reception => reception.IsActive && reception.DeletedAt == null)
            .Where(reception => reception.Id == request.ReceptionEntranceId)
            .Include(reception => reception.ReceptionTransport)
            .Include(reception => reception.OperationalOrders)
                .ThenInclude(order => order.AssignmentOperationals)
            .Include(reception => reception.OperationalOrders)
                .ThenInclude(order => order.Consignees)
            .FirstOrDefaultAsync(cancellationToken);

        if (receptionEntrance is null)
        {
            return _errorManager.ThrowNotFound<bool>("La recepción no existe registrada", "ERP:NOT_FOUND_RECEPTION");
        }

        // Regla: no se puede borrar si el flujo ya avanzó.
        var transport = receptionEntrance.ReceptionTransport;
        var hasVehicleExit = transport.VehicleExit is not null || transport.ContainerExit is not null;

        var hasAdvancedOrders = receptionEntrance.OperationalOrders.Any(order =>
            order.DeletedAt == null && (
                order.Status != OperationalOrderStatus.PendingDocument
                || order.HasAssignmentOperationalActive
                || order.IsInTransit
                || order.AssignmentOperationals.Any(a => a.DeletedAt == null)
                || order.Consignees.Any(c => c.DeletedAt == null)
            ));

        if (hasVehicleExit || hasAdvancedOrders)
        {
            return _errorManager.ThrowBadRequest<bool>(
                "No se puede eliminar la recepción porque ya avanzó en el flujo",
                "ERP:RECEPTION_DELETE_NOT_ALLOWED");
        }

        var now = DateTime.UtcNow;

        receptionEntrance.IsActive = false;
        receptionEntrance.DeletedAt = now;

        if (receptionEntrance.ReceptionTransport is not null)
        {
            receptionEntrance.ReceptionTransport.DeletedAt = now;
        }

        foreach (var order in receptionEntrance.OperationalOrders.Where(o => o.DeletedAt == null))
        {
            order.DeletedAt = now;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return true;
    }
}
