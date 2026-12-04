using MediatR;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Domain.Entities.Bases;

namespace ERP.Core.Warehouse.Api.Application.Features.InventoryReturns.v1.Commands;

public class CreateInventoryReturnCommand : BaseRequest, IRequest<Guid>
{
    public Guid InventoryOutputId { get; set; }
    public InventoryReturnReason Reason { get; set; }
    public string? Observations { get; set; }
    public Guid? PurchaseOrderId { get; set; }
    public List<CreateInventoryReturnItemInput> Items { get; set; } = [];
    public List<string> EvidenceImagesBase64 { get; set; } = [];
}

public class CreateInventoryReturnItemInput
{
    public Guid ProductStockId { get; set; }
    public decimal ReturnedQuantity { get; set; }
    public string? ConditionNotes { get; set; }
}
