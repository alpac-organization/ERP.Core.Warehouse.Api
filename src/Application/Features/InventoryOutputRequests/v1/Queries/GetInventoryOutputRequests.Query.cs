using MediatR;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Warehouse.Api.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Commons.Bases;
using ERP.Core.Warehouse.Api.Application.Features.InventoryOutputRequests.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.InventoryOutputRequests.v1.Queries;

public class GetInventoryOutputRequestsQuery : BaseSupplyRequestQuery, IRequest<PagedResponse<GetInventoryOutputRequestDto>>
{
    public OutputRequestType? RequestType { get; set; }
    public ReasonUse? ReasonUse { get; set; }
    public Guid? EquipmentId { get; set; }
    public Guid? ProductStockId { get; set; }
}
