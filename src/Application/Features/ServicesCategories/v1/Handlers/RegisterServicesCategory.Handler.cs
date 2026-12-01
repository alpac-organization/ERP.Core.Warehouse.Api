using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Commons.Mappings;
using ERP.Core.Warehouse.Api.Application.Features.ServicesCategories.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.ServicesCategories.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.ServicesCategories.v1.Handlers;

public class RegisterServicesCategoryHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager)
    : BaseValidatorHandler<RegisterServicesCategoryCommand, ServicesCategoryIdResult>(_unitOfWork, _errorManager)
{
    public override async Task<ServicesCategoryIdResult> Handle(RegisterServicesCategoryCommand request, CancellationToken cancellationToken)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);
        if (!access.IsSuccess) return access.ErrorResponse!;

        if (access.Role?.RoleType is not (RoleType.Administrator or RoleType.Manager))
            return _errorManager.ThrowUnauthorized<ServicesCategoryIdResult>("No tienes acceso a realizar esta acción", "ERP:INVALID_ACCESS");

        var code = request.Code.Trim().ToUpper();

        var duplicated = await _unitOfWork.ServicesCategories.Entities
            .AsNoTracking()
            .AnyAsync(c => c.DeletedAt == null && c.ServiceType == request.ServiceType && c.Code == code, cancellationToken);

        if (duplicated)
            return _errorManager.ThrowBadRequest<ServicesCategoryIdResult>("El código de la categoría ya existe para este tipo de servicio.", "ERP:SERVICES_CATEGORY_DUPLICATED");

        var category = request.ToServicesCategoryEntity(code);

        await _unitOfWork.ServicesCategories.CreateServicesCategory(category);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new ServicesCategoryIdResult { ServicesCategoryId = category.Id };
    }
}
