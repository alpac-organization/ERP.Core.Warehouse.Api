using MediatR;

using ERP.Core.Domain.Entities.Bases;
using ERP.Core.Database.Domain.Enums;

namespace ERP.Core.Warehouse.Api.Application.Features.InventoryOutputRequests.v1.Commands;

public class RegisterInventoryOutputRequestCommand : BaseRequest, IRequest<string>
{
    public OutputRequestType RequestType { get; set; } = OutputRequestType.Supply;
    public ReasonUse ReasonUse { get; set; } = ReasonUse.Operation;
    public string Justification { get; set; } = null!;
    public Guid? WarehouseId { get; set; }
    public Guid? EquipmentId { get; set; }
    public Guid? CustomerId { get; set; }
    public string? DucaOrTransportOrder { get; set; }
    public List<RegisterInventoryOutputRequestItemDto> Items { get; set; } = [];
}

public class RegisterInventoryOutputRequestItemDto
{
    public Guid ProductStockId { get; set; }
    public decimal Amount { get; set; }
    public Guid? EquipmentId { get; set; }
    public decimal? MileageKm { get; set; }
    public decimal? EngineHours { get; set; }
}
