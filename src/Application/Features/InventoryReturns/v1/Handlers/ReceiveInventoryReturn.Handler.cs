using MediatR;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;
using ERP.Core.Application.Commons.Interfaces.AWS;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Features.InventoryReturns.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.InventoryReturns.v1.Handlers;

public class ReceiveInventoryReturnHandler(
    IUnitOfWork unitOfWork,
    IErrorManager errorManager,
    IS3StorageService s3StorageService)
    : BaseValidatorHandler<ReceiveInventoryReturnCommand, Unit>(unitOfWork, errorManager)
{
    public override async Task<Unit> Handle(ReceiveInventoryReturnCommand request, CancellationToken ct)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode, ct);
        if (!access.IsSuccess) return access.ErrorResponse;

        if (access.Role?.RoleType is not (RoleType.Administrator or RoleType.Supervisor))
            return _errorManager.ThrowUnauthorized<Unit>(
                "No tiene permisos para recibir devoluciones en bodega.",
                "ERP:INVALID_ACCESS");

        var entity = await _unitOfWork.InventoryReturns.Entities
            .Include(r => r.Branch)
            .Where(r =>
                r.Id == request.InventoryReturnId &&
                r.DeletedAt == null &&
                r.Branch.CompanyId == request.CompanyId)
            .FirstOrDefaultAsync(ct);

        if (entity is null)
            return _errorManager.ThrowNotFound<Unit>(
                "La devolución de inventario no fue encontrada.",
                "ERP:INVENTORY_RETURN_NOT_FOUND");

        if (entity.Status != InventoryReturnStatus.Approved)
            return _errorManager.ThrowBadRequest<Unit>(
                "La devolución debe estar aprobada por el jefe directo antes de procesarse en bodega.",
                "ERP:INVENTORY_RETURN_NOT_APPROVED");

        if (request.RejectEntry)
        {
            if (string.IsNullOrWhiteSpace(request.RejectionReason))
                return _errorManager.ThrowBadRequest<Unit>(
                    "Debe indicar el motivo del rechazo de entrada en inventario.",
                    "ERP:INVENTORY_RETURN_REJECTION_REASON_REQUIRED");

            entity.Status = InventoryReturnStatus.Rejected;
            entity.RejectionReason = request.RejectionReason.Trim();
            entity.ReceivedByUserId = request.UserId;
            entity.ReceivedAt = DateTime.UtcNow;

            await _unitOfWork.InventoryReturns.UpdateAsync(entity);
            await _unitOfWork.SaveChangesAsync(ct);

            return Unit.Value;
        }

        if (!string.IsNullOrWhiteSpace(request.ActaSignedBase64))
        {
            entity.ActaSignedUrl = await s3StorageService.UploadImageAsync(
                "Warehouse",
                "InventoryReturnsActa",
                request.ActaSignedBase64,
                ct);
        }

        if (!string.IsNullOrWhiteSpace(request.Observations))
        {
            entity.Observations = string.IsNullOrWhiteSpace(entity.Observations)
                ? request.Observations.Trim()
                : $"{entity.Observations}\n[Recepción bodega]: {request.Observations.Trim()}";
        }

        // El producto queda en tránsito / no disponible hasta definir su resolución final.
        entity.Status = request.SendToSupplierClaim && entity.Reason == InventoryReturnReason.IncorrectOrWrongProduct
            ? InventoryReturnStatus.UnderSupplierClaim
            : InventoryReturnStatus.InTransit;
        entity.ReceivedByUserId = request.UserId;
        entity.ReceivedAt = DateTime.UtcNow;

        await _unitOfWork.InventoryReturns.UpdateAsync(entity);
        await _unitOfWork.SaveChangesAsync(ct);

        return Unit.Value;
    }
}
