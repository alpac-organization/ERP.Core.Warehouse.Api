using MediatR;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Domain.Entities.Bases;

namespace ERP.Core.Warehouse.Api.Application.Features.InventoryReturns.v1.Commands;

public class ResolveInventoryReturnCommand : BaseRequest, IRequest<Unit>
{
    public Guid InventoryReturnId { get; set; }
    public InventoryReturnResolutionType ResolutionType { get; set; }
    public string? ResolutionNotes { get; set; }
    public string? CreditNoteOrReceiptNumber { get; set; }
    public bool RejectEntry { get; set; }
    public string? RejectionReason { get; set; }
}
