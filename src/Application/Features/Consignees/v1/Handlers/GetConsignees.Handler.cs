using AutoMapper;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Consignees.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.Consignees.v1.Queries;

namespace ERP.Core.Warehouse.Api.Application.Features.Consignees.v1.Handlers;

public class GetConsigneesHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager, IMapper _mapper)
    : BaseValidatorHandler<GetConsigneesQuery, PagedResponse<ConsigneeDto>>(_unitOfWork, _errorManager)
{
    public override async Task<PagedResponse<ConsigneeDto>> Handle(GetConsigneesQuery request, CancellationToken cancellationToken)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);
        if (!access.IsSuccess) return access.ErrorResponse!;

        var consigneesQuery = _unitOfWork.Consignees.Entities
            .Where(c => c.DeletedAt == null)
            .AsNoTracking();

        var totalRecords = await consigneesQuery.CountAsync(cancellationToken);

        var consignees = await consigneesQuery
            .OrderBy(c => c.Name)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResponse<ConsigneeDto>(
            _mapper.Map<List<ConsigneeDto>>(consignees),
            request.PageNumber,
            request.PageSize,
            totalRecords
        );
    }
}
