using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Features.ProductPresentations.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.ProductPresentations.v1.Queries;

namespace ERP.Core.Warehouse.Api.Application.Features.ProductPresentations.v1.Handlers;

public class GetProductPresentationsHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager) : BaseValidatorHandler<GetProductPresentationsQuery, List<ProductPresentationDto>>(_unitOfWork, _errorManager)
{
    public override async Task<List<ProductPresentationDto>> Handle(GetProductPresentationsQuery request, CancellationToken cancellationToken)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);
        if (!access.IsSuccess) return access.ErrorResponse!;

        var presentationsQuery = _unitOfWork.MerchandisePresentations.Entities
            .Where(p => p.DeletedAt == null)
            .AsNoTracking();

        if (request.MerchandiseId.HasValue)
            presentationsQuery = presentationsQuery.Where(p => p.MerchandiseId == request.MerchandiseId.Value);

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim().ToLower();
            presentationsQuery = presentationsQuery.Where(p => p.Name.ToLower().Contains(search));
        }

        return await presentationsQuery
            .OrderBy(p => p.Name)
            .Select(p => new ProductPresentationDto
            {
                MerchandisePresentationId = p.Id,
                MerchandiseId = p.MerchandiseId,
                Name = p.Name
            })
            .ToListAsync(cancellationToken);
    }
}
