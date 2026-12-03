using MediatR;
using ERP.Core.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.InventoryReturns.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.InventoryReturns.v1.Queries;

public class GetInventoryReturnDetailQuery : BaseRequest, IRequest<InventoryReturnDetailDto>
{
    public Guid InventoryReturnId { get; set; }
}
