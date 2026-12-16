using Microsoft.EntityFrameworkCore;
using ERP.Core.Application.Commons.Interfaces;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;
using ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Handlers;

public class DeleteMerchandiseHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager)
    : BaseValidatorHandler<DeleteMerchandiseCommand, bool>(_unitOfWork, _errorManager)
{
    public override async Task<bool> Handle(DeleteMerchandiseCommand request, CancellationToken cancellationToken)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);
        if (!access.IsSuccess) return access.ErrorResponse!;
        if (access.Role?.RoleType is not (RoleType.Administrator or RoleType.Manager))
            return _errorManager.ThrowUnauthorized<bool>("No tienes acceso a realizar esta acción", "ERP:INVALID_ACCESS");

        var merchandise = await _unitOfWork.Merchandises.Entities
            .FirstOrDefaultAsync(m => m.Id == request.MerchandiseId && m.DeletedAt == null, cancellationToken);
        if (merchandise is null)
            return _errorManager.ThrowNotFound<bool>("La mercadería no existe.", "ERP:MERCHANDISE_NOT_FOUND");

        var hasPresentations = await _unitOfWork.MerchandisePresentations.Entities
            .AnyAsync(p => p.MerchandiseId == request.MerchandiseId && p.DeletedAt == null, cancellationToken);
        if (hasPresentations)
            return _errorManager.ThrowBadRequest<bool>("No se puede eliminar una mercadería con presentaciones activas.", "ERP:MERCHANDISE_HAS_PRESENTATIONS");

        merchandise.IsActive = false;
        merchandise.DeletedAt = DateTime.UtcNow;
        await _unitOfWork.Merchandises.UpdateAsync(merchandise);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }
}
