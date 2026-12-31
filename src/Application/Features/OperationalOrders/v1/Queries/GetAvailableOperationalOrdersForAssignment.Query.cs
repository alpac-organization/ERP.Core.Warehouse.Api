using MediatR;

using ERP.Core.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.OperationalOrders.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.OperationalOrders.v1.Queries
{
    public class GetAvailableOperationalOrdersForAssignmentQuery : BaseRequest, IRequest<PagedResponse<AvailableAssignmentOperationalOrderDto>>
    {
        public string? PoCode { get; set; }
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 10;
    }
}
