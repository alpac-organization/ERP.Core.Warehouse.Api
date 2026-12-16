using Microsoft.EntityFrameworkCore;
using ERP.Core.Application.Commons.Interfaces;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;
using ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Commands.Presentations;

namespace ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Handlers.Presentations;

public class DeleteMerchandisePresentationHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager)
    : BaseValidatorHandler<DeleteMerchandisePresentationCommand, bool>(_unitOfWork, _errorManager)
{
    public override async Task<bool> Handle(DeleteMerchandisePresentationCommand request, CancellationToken cancellationToken)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);
        if (!access.IsSuccess) return access.ErrorResponse!;
        if (access.Role?.RoleType is not (RoleType.Administrator or RoleType.Manager))
            return _errorManager.ThrowUnauthorized<bool>("No tienes acceso a realizar esta acción", "ERP:INVALID_ACCESS");

        var presentation = await _unitOfWork.MerchandisePresentations.Entities
            .FirstOrDefaultAsync(p => p.Id == request.MerchandisePresentationId && p.MerchandiseId == request.MerchandiseId && p.DeletedAt == null, cancellationToken);
        if (presentation is null)
            return _errorManager.ThrowNotFound<bool>("La presentación no existe.", "ERP:PRESENTATION_NOT_FOUND");

        presentation.DeletedAt = DateTime.UtcNow;
        await _unitOfWork.MerchandisePresentations.UpdateAsync(presentation);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }
}
