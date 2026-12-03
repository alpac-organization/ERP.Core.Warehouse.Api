using MediatR;
using ERP.Core.Domain.Entities.Bases;

namespace ERP.Core.Warehouse.Api.Application.Features.InventoryReturns.v1.Commands;

public class ReviewInventoryReturnCommand : BaseRequest, IRequest<Unit>
{
    public Guid InventoryReturnId { get; set; }
    public bool Approve { get; set; }
    public string? RejectionReason { get; set; }
}
