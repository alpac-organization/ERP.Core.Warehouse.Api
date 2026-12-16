using Microsoft.EntityFrameworkCore;
using ERP.Core.Application.Commons.Interfaces;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;
using ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Queries.Presentations;

namespace ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Handlers.Presentations;

public class GetMerchandisePresentationsHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager)
    : BaseValidatorHandler<GetMerchandisePresentationsQuery, List<MerchandisePresentationDto>>(_unitOfWork, _errorManager)
{
    public override async Task<List<MerchandisePresentationDto>> Handle(GetMerchandisePresentationsQuery request, CancellationToken cancellationToken)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);
        if (!access.IsSuccess) return access.ErrorResponse!;

        var merchandiseExists = await _unitOfWork.Merchandises.Entities.AsNoTracking()
            .AnyAsync(m => m.Id == request.MerchandiseId && m.DeletedAt == null, cancellationToken);
        if (!merchandiseExists)
            return _errorManager.ThrowNotFound<List<MerchandisePresentationDto>>("La mercadería no existe.", "ERP:MERCHANDISE_NOT_FOUND");

        var q = _unitOfWork.MerchandisePresentations.Entities.AsNoTracking()
            .Where(p => p.DeletedAt == null && p.MerchandiseId == request.MerchandiseId);
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim().ToLower();
            q = q.Where(p => p.Name.ToLower().Contains(search));
        }
        return await q.OrderBy(p => p.Name).Select(p => new MerchandisePresentationDto
        {
            MerchandisePresentationId = p.Id,
            MerchandiseId = p.MerchandiseId,
            Name = p.Name
        }).ToListAsync(cancellationToken);
    }
}
