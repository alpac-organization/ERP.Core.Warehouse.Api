using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Bases;

namespace ERP.Core.Warehouse.Api.Application.Features.PurchaseRequests.v1.Dtos
{
    public class PurchaseRequestDto
    {
        public string? Code { get; set; }
        public Guid PurchaseRequestId { get; set; }
        public DateOnly RequestDate { get; set; }
        public DateOnly? RevisionDate { get; set; }

        public PriorityLevel PriorityLevel { get; set; }
        public DestinationRequest Destination { get; set; }
        public PurchaseRequestType RequestType { get; set; }
        public PurchaseRequestStatus RequestStatus { get; set; }

        public string? AnnulmentReason { get; set; }
        public string? WorkAreaName { get; set; }
        public string? BranchName { get; set; }
        public int TotalItemsCount { get; set; }
        public int QuotedItemsCount { get; set; }
        public int AcceptedItemsCount { get; set; }
        public int MinRequiredSuppliers { get; set; }
        public string QuotationProgressStatus { get; set; } = "Pending";
        public UserInformation? CreatorUserInformation { get; set; }
        public UserInformation? AnnulledByUserInformation { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
