using AutoMapper;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Features.ServicesCategories.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.ServicesCategories.v1.Queries;

namespace ERP.Core.Warehouse.Api.Application.Features.ServicesCategories.v1.Handlers;

public class GetServicesCategoriesHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager, IMapper _mapper)
    : BaseValidatorHandler<GetServicesCategoriesQuery, List<ServicesCategoryDto>>(_unitOfWork, _errorManager)
{
    public override async Task<List<ServicesCategoryDto>> Handle(GetServicesCategoriesQuery request, CancellationToken cancellationToken)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);
        if (!access.IsSuccess) return access.ErrorResponse!;

        var categoriesQuery = _unitOfWork.ServicesCategories.Entities
            .Where(c => c.DeletedAt == null)
            .AsNoTracking();

        if (request.ServiceType.HasValue)
            categoriesQuery = categoriesQuery.Where(c => c.ServiceType == request.ServiceType.Value);

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim();
            categoriesQuery = categoriesQuery.Where(c =>
                EF.Functions.ILike(c.Code, $"%{search}%") ||
                EF.Functions.ILike(c.Name, $"%{search}%"));
        }

        var categories = await categoriesQuery
            .OrderBy(c => c.ServiceType)
            .ThenBy(c => c.Code)
            .ToListAsync(cancellationToken);

        return _mapper.Map<List<ServicesCategoryDto>>(categories);
    }
}
