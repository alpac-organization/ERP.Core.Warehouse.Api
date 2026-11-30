using MediatR;
using ERP.Core.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Consignees.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.Consignees.v1.Queries;

public class GetConsigneesQuery : BaseRequest, IRequest<PagedResponse<ConsigneeDto>>
{
    public int PageSize { get; set; }
    public int PageNumber { get; set; }
}
