using Microsoft.EntityFrameworkCore;
using ERP.Core.Application.Commons.Interfaces;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;
using ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Queries;

namespace ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Handlers;

public class GetMerchandisesHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager)
    : BaseValidatorHandler<GetMerchandisesQuery, List<MerchandiseDto>>(_unitOfWork, _errorManager)
{
    public override async Task<List<MerchandiseDto>> Handle(GetMerchandisesQuery request, CancellationToken cancellationToken)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);
        if (!access.IsSuccess) return access.ErrorResponse!;

        var query = _unitOfWork.Merchandises.Entities.Where(m => m.DeletedAt == null).AsNoTracking();
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim().ToLower();
            query = query.Where(m => m.Name.ToLower().Contains(search) || (m.Description != null && m.Description.ToLower().Contains(search)));
        }
        if (request.Category.HasValue) query = query.Where(m => m.Category == request.Category.Value);

        return await query.OrderBy(m => m.Name).Select(m => new MerchandiseDto
        {
            MerchandiseId = m.Id,
            Name = m.Name,
            Description = m.Description,
            Category = m.Category,
            IsActive = m.IsActive
        }).ToListAsync(cancellationToken);
    }
}
