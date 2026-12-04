using MediatR;
using ERP.Core.Domain.Entities.Bases;

namespace ERP.Core.Warehouse.Api.Application.Features.InventoryReturns.v1.Commands;

public class ReceiveInventoryReturnCommand : BaseRequest, IRequest<Unit>
{
    public Guid InventoryReturnId { get; set; }
    public string? ActaSignedBase64 { get; set; }
    public string? Observations { get; set; }
    public bool SendToSupplierClaim { get; set; }
    public bool RejectEntry { get; set; }
    public string? RejectionReason { get; set; }
}
