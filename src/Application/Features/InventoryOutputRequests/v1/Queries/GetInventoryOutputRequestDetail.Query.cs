using MediatR;

using ERP.Core.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.InventoryOutputRequests.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.InventoryOutputRequests.v1.Queries;

public class GetInventoryOutputRequestDetailQuery : BaseRequest, IRequest<GetInventoryOutputRequestDetailDto>
{
    public Guid InventoryOutputRequestId { get; set; }
}
