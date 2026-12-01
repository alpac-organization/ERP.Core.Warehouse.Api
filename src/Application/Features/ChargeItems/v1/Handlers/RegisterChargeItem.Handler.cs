using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Commons.Mappings;
using ERP.Core.Warehouse.Api.Application.Features.ChargeItems.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.ChargeItems.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.ChargeItems.v1.Handlers;

public class RegisterChargeItemHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager)
    : BaseValidatorHandler<RegisterChargeItemCommand, ChargeItemIdResult>(_unitOfWork, _errorManager)
{
    public override async Task<ChargeItemIdResult> Handle(RegisterChargeItemCommand request, CancellationToken cancellationToken)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);
        if (!access.IsSuccess) return access.ErrorResponse!;

        if (access.Role?.RoleType is not (RoleType.Administrator or RoleType.Manager))
            return _errorManager.ThrowUnauthorized<ChargeItemIdResult>("No tienes acceso a realizar esta acción", "ERP:INVALID_ACCESS");

        var categoryExists = await _unitOfWork.ServicesCategories.Entities
            .AsNoTracking()
            .AnyAsync(c => c.Id == request.ServicesCategoryId && c.DeletedAt == null, cancellationToken);

        if (!categoryExists)
            return _errorManager.ThrowNotFound<ChargeItemIdResult>(
                "La categoría de servicio no existe.",
                "ERP:SERVICES_CATEGORY_NOT_FOUND");

        var code = request.Code.Trim().ToUpper();

        var duplicated = await _unitOfWork.ChargeItems.Entities
            .AsNoTracking()
            .AnyAsync(i =>
                i.DeletedAt == null &&
                i.ServicesCategoryId == request.ServicesCategoryId &&
                i.Code == code, cancellationToken);

        if (duplicated)
            return _errorManager.ThrowBadRequest<ChargeItemIdResult>(
                "El código del rubro ya existe en esta categoría.",
                "ERP:CHARGE_ITEM_DUPLICATED");

        var chargeItem = request.ToChargeItemEntity(request.ServicesCategoryId, code);

        await _unitOfWork.ChargeItems.CreateChargeItem(chargeItem);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new ChargeItemIdResult { ChargeItemId = chargeItem.Id };
    }
}
