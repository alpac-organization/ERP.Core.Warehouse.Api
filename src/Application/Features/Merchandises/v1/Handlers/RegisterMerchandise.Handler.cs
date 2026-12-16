using Microsoft.EntityFrameworkCore;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Application.Commons.Interfaces;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Commands;
using ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Handlers;

public class RegisterMerchandiseHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager)
    : BaseValidatorHandler<RegisterMerchandiseCommand, MerchandiseIdResult>(_unitOfWork, _errorManager)
{
    public override async Task<MerchandiseIdResult> Handle(RegisterMerchandiseCommand request, CancellationToken cancellationToken)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);
        if (!access.IsSuccess) return access.ErrorResponse!;

        var name = request.Name.Trim();

        var duplicated = await _unitOfWork.Merchandises.Entities
            .AsNoTracking()
            .AnyAsync(m => m.DeletedAt == null && m.Name.ToLower() == name.ToLower(), cancellationToken);

        if (duplicated)
            return _errorManager.ThrowBadRequest<MerchandiseIdResult>("La mercadería ya existe.", "ERP:MERCHANDISE_DUPLICATED");

        var merchandise = new ERP.Core.Database.Domain.Entities.Catalogs.Merchandise
        {
            Id = Guid.NewGuid(),
            Name = name,
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            Category = request.Category,
            IsActive = true
        };

        await _unitOfWork.Merchandises.RegisterMerchandise(merchandise);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new MerchandiseIdResult { MerchandiseId = merchandise.Id };
    }
}
