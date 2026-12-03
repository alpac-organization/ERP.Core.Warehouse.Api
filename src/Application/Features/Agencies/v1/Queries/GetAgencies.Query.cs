using MediatR;
using ERP.Core.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Agencies.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.Agencies.v1.Queries;

public class GetAgenciesQuery : BaseRequest, IRequest<PagedResponse<AgencyDto>>
{
    public int PageSize { get; set; }
    public int PageNumber { get; set; }
}
