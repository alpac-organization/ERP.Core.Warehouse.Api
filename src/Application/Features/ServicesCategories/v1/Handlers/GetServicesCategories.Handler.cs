using AutoMapper;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.ServicesCategories.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.ServicesCategories.v1.Queries;

namespace ERP.Core.Warehouse.Api.Application.Features.ServicesCategories.v1.Handlers;

public class GetServicesCategoriesHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager, IMapper _mapper)
    : BaseValidatorHandler<GetServicesCategoriesQuery, PagedResponse<ServicesCategoryDto>>(_unitOfWork, _errorManager)
{
    public override async Task<PagedResponse<ServicesCategoryDto>> Handle(GetServicesCategoriesQuery request, CancellationToken cancellationToken)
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

        var totalRecords = await categoriesQuery.CountAsync(cancellationToken);

        var categories = await categoriesQuery
            .OrderBy(c => c.ServiceType)
            .ThenBy(c => c.Code)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResponse<ServicesCategoryDto>(
            _mapper.Map<List<ServicesCategoryDto>>(categories),
            request.PageNumber,
            request.PageSize,
            totalRecords
        );
    }
}
