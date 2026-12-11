namespace ERP.Core.Warehouse.Api.Application.Features.PurchaseRequests.v1.Dtos;

public sealed class PurchaseRequestTimingsReportDto
{
    public DateTime GeneratedAt { get; set; }
    public string? GeneratedBy { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public string? StatusFilter { get; set; }
    public string? CodeFilter { get; set; }

    public int TotalRequests { get; set; }
    public double? AvgBossApprovalHours { get; set; }
    public double? AvgQuotationHours { get; set; }
    public double? AvgAccountingReviewHours { get; set; }
    public double? AvgManagementReviewHours { get; set; }
    public double? AvgPurchaseOrderProcessHours { get; set; }
    public double? AvgTotalCycleHours { get; set; }

    public List<PurchaseRequestTimingItemDto> Items { get; set; } = [];
}

public sealed class PurchaseRequestTimingItemDto
{
    public string Code { get; set; } = string.Empty;
    public string RequestType { get; set; } = string.Empty;
    public string PriorityLevel { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string AreaName { get; set; } = string.Empty;
    public string BranchName { get; set; } = string.Empty;
    public string RequestedBy { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public double? BossApprovalHours { get; set; }
    public string BossApprovalLabel { get; set; } = "—";

    public double? QuotationHours { get; set; }
    public string QuotationLabel { get; set; } = "—";

    public double? AccountingReviewHours { get; set; }
    public string AccountingReviewLabel { get; set; } = "—";

    public double? ManagementReviewHours { get; set; }
    public string ManagementReviewLabel { get; set; } = "—";

    public double? PurchaseOrderProcessHours { get; set; }
    public string PurchaseOrderProcessLabel { get; set; } = "—";

    public double? TotalCycleHours { get; set; }
    public string TotalCycleLabel { get; set; } = "—";
}
