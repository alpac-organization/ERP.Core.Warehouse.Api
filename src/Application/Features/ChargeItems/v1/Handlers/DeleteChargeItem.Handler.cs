using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Features.ChargeItems.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.ChargeItems.v1.Handlers;

public class DeleteChargeItemHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager)
    : BaseValidatorHandler<DeleteChargeItemCommand, bool>(_unitOfWork, _errorManager)
{
    public override async Task<bool> Handle(DeleteChargeItemCommand request, CancellationToken cancellationToken)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);
        if (!access.IsSuccess) return access.ErrorResponse!;

        if (access.Role?.RoleType is not RoleType.Administrator)
            return _errorManager.ThrowUnauthorized<bool>("No tienes acceso a realizar esta acción", "ERP:INVALID_ACCESS");

        var chargeItem = await _unitOfWork.ChargeItems.Entities
            .FirstOrDefaultAsync(i =>
                i.Id == request.ChargeItemId &&
                i.ServicesCategoryId == request.ServicesCategoryId &&
                i.DeletedAt == null, cancellationToken);

        if (chargeItem is null)
            return _errorManager.ThrowNotFound<bool>(
                "El rubro no existe.",
                "ERP:CHARGE_ITEM_NOT_FOUND");

        var hasRates = await _unitOfWork.Rates.Entities
            .AnyAsync(r => r.ChargeItemId == request.ChargeItemId && r.DeletedAt == null, cancellationToken);

        if (hasRates)
            return _errorManager.ThrowBadRequest<bool>(
                "No se puede eliminar un rubro con tarifas asociadas.",
                "ERP:CHARGE_ITEM_HAS_RATES");

        chargeItem.IsActive = false;
        chargeItem.DeletedAt = DateTime.UtcNow;

        await _unitOfWork.ChargeItems.UpdateAsync(chargeItem);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return true;
    }
}
