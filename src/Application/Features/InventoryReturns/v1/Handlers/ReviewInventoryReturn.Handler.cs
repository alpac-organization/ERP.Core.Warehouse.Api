using MediatR;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Features.InventoryReturns.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.InventoryReturns.v1.Handlers;

public class ReviewInventoryReturnHandler(IUnitOfWork unitOfWork, IErrorManager errorManager)
    : BaseValidatorHandler<ReviewInventoryReturnCommand, Unit>(unitOfWork, errorManager)
{
    public override async Task<Unit> Handle(ReviewInventoryReturnCommand request, CancellationToken ct)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode, ct);
        if (!access.IsSuccess) return access.ErrorResponse;

        if (access.Role?.RoleType is not (RoleType.Administrator or RoleType.Manager or RoleType.Supervisor))
            return _errorManager.ThrowUnauthorized<Unit>(
                "Solo el jefe directo, gerentes o administradores pueden aprobar o rechazar devoluciones.",
                "ERP:INVALID_ACCESS");

        var entity = await _unitOfWork.InventoryReturns.Entities
            .Include(r => r.Branch)
            .FirstOrDefaultAsync(r =>
                r.Id == request.InventoryReturnId &&
                r.DeletedAt == null &&
                r.Branch.CompanyId == request.CompanyId, ct);

        if (entity is null)
            return _errorManager.ThrowNotFound<Unit>(
                "La devolución de inventario no fue encontrada.",
                "ERP:INVENTORY_RETURN_NOT_FOUND");

        if (access.Role?.RoleType == RoleType.Supervisor && access.Profile.AreaId != entity.WorkAreaId)
            return _errorManager.ThrowUnauthorized<Unit>(
                "Solo el jefe directo del área solicitante puede aprobar o rechazar esta devolución.",
                "ERP:INVALID_ACCESS");

        if (entity.Status != InventoryReturnStatus.PendingApproval)
            return _errorManager.ThrowBadRequest<Unit>(
                "Solo se pueden aprobar o rechazar devoluciones pendientes de aprobación.",
                "ERP:INVENTORY_RETURN_INVALID_STATUS");

        if (!request.Approve && string.IsNullOrWhiteSpace(request.RejectionReason))
            return _errorManager.ThrowBadRequest<Unit>(
                "Debe indicar el motivo de rechazo.",
                "ERP:INVENTORY_RETURN_REJECTION_REASON_REQUIRED");

        entity.Status = request.Approve
            ? InventoryReturnStatus.Approved
            : InventoryReturnStatus.Rejected;
        entity.ApprovedByUserId = request.UserId;
        entity.ApprovedAt = DateTime.UtcNow;
        entity.RejectionReason = request.Approve ? null : request.RejectionReason?.Trim();

        await _unitOfWork.InventoryReturns.UpdateAsync(entity);
        await _unitOfWork.SaveChangesAsync(ct);

        return Unit.Value;
    }
}
