using Microsoft.EntityFrameworkCore;
using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Commands;
using ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Handlers;

public class UpdateMerchandiseHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager)
    : BaseValidatorHandler<UpdateMerchandiseCommand, MerchandiseIdResult>(_unitOfWork, _errorManager)
{
    public override async Task<MerchandiseIdResult> Handle(UpdateMerchandiseCommand request, CancellationToken cancellationToken)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);
        if (!access.IsSuccess) return access.ErrorResponse!;

        var merchandise = await _unitOfWork.Merchandises.Entities
            .FirstOrDefaultAsync(m => m.Id == request.MerchandiseId && m.DeletedAt == null, cancellationToken);
        if (merchandise is null)
            return _errorManager.ThrowNotFound<MerchandiseIdResult>("La mercadería no existe.", "ERP:MERCHANDISE_NOT_FOUND");

        var name = request.Name.Trim();
        var duplicated = await _unitOfWork.Merchandises.Entities.AsNoTracking()
            .AnyAsync(m => m.DeletedAt == null && m.Id != request.MerchandiseId && m.Name.ToLower() == name.ToLower(), cancellationToken);
        if (duplicated)
            return _errorManager.ThrowBadRequest<MerchandiseIdResult>("La mercadería ya existe.", "ERP:MERCHANDISE_DUPLICATED");

        merchandise.Name = name;
        merchandise.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        merchandise.Category = request.Category;
        merchandise.IsActive = request.IsActive;

        await _unitOfWork.Merchandises.UpdateAsync(merchandise);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return new MerchandiseIdResult { MerchandiseId = merchandise.Id };
    }
}
