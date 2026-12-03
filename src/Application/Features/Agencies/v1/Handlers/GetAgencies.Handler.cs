using AutoMapper;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Agencies.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.Agencies.v1.Queries;

namespace ERP.Core.Warehouse.Api.Application.Features.Agencies.v1.Handlers;

public class GetAgenciesHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager, IMapper _mapper)
    : BaseValidatorHandler<GetAgenciesQuery, PagedResponse<AgencyDto>>(_unitOfWork, _errorManager)
{
    public override async Task<PagedResponse<AgencyDto>> Handle(GetAgenciesQuery request, CancellationToken cancellationToken)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);
        if (!access.IsSuccess) return access.ErrorResponse!;

        var agenciesQuery = _unitOfWork.Agencies.Entities
            .Where(a => a.DeletedAt == null)
            .AsNoTracking();

        var totalRecords = await agenciesQuery.CountAsync(cancellationToken);

        var agencies = await agenciesQuery
            .OrderBy(a => a.Name)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResponse<AgencyDto>(
            _mapper.Map<List<AgencyDto>>(agencies),
            request.PageNumber,
            request.PageSize,
            totalRecords
        );
    }
}
