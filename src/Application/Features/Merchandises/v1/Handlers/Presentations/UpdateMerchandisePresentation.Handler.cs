using Microsoft.EntityFrameworkCore;
using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Commands.Presentations;
using ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Handlers.Presentations;

public class UpdateMerchandisePresentationHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager)
    : BaseValidatorHandler<UpdateMerchandisePresentationCommand, MerchandisePresentationDto>(_unitOfWork, _errorManager)
{
    public override async Task<MerchandisePresentationDto> Handle(UpdateMerchandisePresentationCommand request, CancellationToken cancellationToken)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);
        if (!access.IsSuccess) return access.ErrorResponse!;

        var presentation = await _unitOfWork.MerchandisePresentations.Entities
            .FirstOrDefaultAsync(p => p.Id == request.MerchandisePresentationId && p.MerchandiseId == request.MerchandiseId && p.DeletedAt == null, cancellationToken);

        if (presentation is null)
            return _errorManager.ThrowNotFound<MerchandisePresentationDto>("La presentación no existe.", "ERP:PRESENTATION_NOT_FOUND");

        var name = request.Name.Trim();

        var duplicated = await _unitOfWork.MerchandisePresentations.Entities.AsNoTracking()
            .AnyAsync(p => p.DeletedAt == null && p.MerchandiseId == request.MerchandiseId && p.Id != request.MerchandisePresentationId && p.Name.ToLower() == name.ToLower(), cancellationToken);

        if (duplicated)
            return _errorManager.ThrowBadRequest<MerchandisePresentationDto>("La presentación ya existe.", "ERP:PRESENTATION_DUPLICATED");

        presentation.Name = name;

        await _unitOfWork.MerchandisePresentations.UpdateAsync(presentation);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        
        return new MerchandisePresentationDto { MerchandisePresentationId = presentation.Id, MerchandiseId = presentation.MerchandiseId, Name = presentation.Name };
    }
}
