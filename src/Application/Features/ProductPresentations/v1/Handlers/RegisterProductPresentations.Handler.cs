using MediatR;

using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Catalogs;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Features.ProductPresentations.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.ProductPresentations.v1.Handlers;

public class RegisterProductPresentationsHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager)
    : BaseValidatorHandler<RegisterProductPresentationsCommand, Unit>(_unitOfWork, _errorManager)
{
    public override async Task<Unit> Handle(RegisterProductPresentationsCommand request, CancellationToken cancellationToken)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);
        if (!access.IsSuccess) return access.ErrorResponse!;

        if (access.Role?.RoleType is not (RoleType.Administrator or RoleType.Manager or RoleType.Supervisor))
            return _errorManager.ThrowUnauthorized<Unit>("No tienes acceso a realizar esta acción", "ERP:INVALID_ACCESS");

        if (request.Presentations.Count == 0)
            return _errorManager.ThrowBadRequest<Unit>("Debe indicar al menos una presentación.", "ERP:PRESENTATIONS_REQUIRED");

        var merchandiseExists = await _unitOfWork.Merchandises.Entities
            .AnyAsync(m => m.Id == request.MerchandiseId, cancellationToken);

        if (!merchandiseExists)
            return _errorManager.ThrowNotFound<Unit>("La mercadería seleccionada no existe.", "ERP:MERCHANDISE_NOT_FOUND");

        var names = request.Presentations
            .Select(p => p.Name.Trim())
            .ToList();

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var name in names)
        {
            if (!seen.Add(name))
                return _errorManager.ThrowBadRequest<Unit>(
                    "La carga contiene presentaciones duplicadas.",
                    "ERP:PRODUCT_PRESENTATION_DUPLICATED");
        }

        var existingNames = await _unitOfWork.MerchandisePresentations.Entities
            .AsNoTracking()
            .Where(p => p.DeletedAt == null && p.MerchandiseId == request.MerchandiseId)
            .Select(p => p.Name)
            .ToListAsync(cancellationToken);

        var existingSet = new HashSet<string>(existingNames, StringComparer.OrdinalIgnoreCase);

        if (names.Any(existingSet.Contains))
            return _errorManager.ThrowBadRequest<Unit>(
                "Una o más presentaciones ya están registradas.",
                "ERP:PRODUCT_PRESENTATION_DUPLICATED");

        var presentations = names
            .Select(name => new MerchandisePresentation
            {
                Id = Guid.NewGuid(),
                Name = name,
                MerchandiseId = request.MerchandiseId
            })
            .ToList();

        foreach (var presentation in presentations)
            await _unitOfWork.MerchandisePresentations.RegisterMerchandisePresentation(presentation);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
