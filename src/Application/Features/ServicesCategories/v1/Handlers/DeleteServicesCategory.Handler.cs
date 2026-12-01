using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Features.ServicesCategories.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.ServicesCategories.v1.Handlers;

public class DeleteServicesCategoryHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager)
    : BaseValidatorHandler<DeleteServicesCategoryCommand, bool>(_unitOfWork, _errorManager)
{
    public override async Task<bool> Handle(DeleteServicesCategoryCommand request, CancellationToken cancellationToken)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);
        if (!access.IsSuccess) return access.ErrorResponse!;

        if (access.Role?.RoleType is not RoleType.Administrator)
            return _errorManager.ThrowUnauthorized<bool>("No tienes acceso a realizar esta acción", "ERP:INVALID_ACCESS");

        var category = await _unitOfWork.ServicesCategories.Entities
            .FirstOrDefaultAsync(c => c.Id == request.ServicesCategoryId && c.DeletedAt == null, cancellationToken);

        if (category is null)
            return _errorManager.ThrowNotFound<bool>("La categoría de servicio no existe.", "ERP:SERVICES_CATEGORY_NOT_FOUND");

        var hasChargeItems = await _unitOfWork.ChargeItems.Entities
            .AnyAsync(i => i.ServicesCategoryId == request.ServicesCategoryId && i.DeletedAt == null, cancellationToken);

        if (hasChargeItems)
            return _errorManager.ThrowBadRequest<bool>("No se puede eliminar una categoría con rubros asociados.", "ERP:SERVICES_CATEGORY_HAS_CHARGE_ITEMS");

        category.IsActive = false;
        category.DeletedAt = DateTime.UtcNow;

        await _unitOfWork.ServicesCategories.UpdateAsync(category);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return true;
    }
}
