using ERP.Core.Database.Domain.Enums;

namespace ERP.Core.Warehouse.Api.Application.Features.InventoryReturns.v1.Dtos;

public class InventoryReturnDetailDto
{
    public Guid InventoryReturnId { get; set; }
    public string Code { get; set; } = default!;
    public Guid InventoryOutputId { get; set; }
    public string OutputCode { get; set; } = default!;
    public string? RequestCode { get; set; }
    public string? RequestType { get; set; }

    public InventoryReturnReason Reason { get; set; }
    public InventoryReturnStatus Status { get; set; }
    public InventoryReturnResolutionType? ResolutionType { get; set; }

    public string? Observations { get; set; }
    public string? ResolutionNotes { get; set; }
    public string? RejectionReason { get; set; }
    public string? CreditNoteOrReceiptNumber { get; set; }
    public string? ActaSignedUrl { get; set; }

    public Guid BranchId { get; set; }
    public string BranchName { get; set; } = default!;
    public Guid WorkAreaId { get; set; }
    public string WorkAreaName { get; set; } = default!;
    public Guid CostCenterId { get; set; }
    public string CostCenterName { get; set; } = default!;
    public Guid? WarehouseId { get; set; }
    public string? WarehouseName { get; set; }
    public Guid? PurchaseOrderId { get; set; }

    public string RequestedByUserName { get; set; } = default!;
    public string? RequestedByUserEmail { get; set; }
    public string? RequestedByUserPictureUrl { get; set; }
    public string? ApprovedByUserName { get; set; }
    public string? ApprovedByUserEmail { get; set; }
    public string? ApprovedByUserPictureUrl { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public string? ReceivedByUserName { get; set; }
    public string? ReceivedByUserEmail { get; set; }
    public string? ReceivedByUserPictureUrl { get; set; }
    public DateTime? ReceivedAt { get; set; }
    public string? ResolvedByUserName { get; set; }
    public string? ResolvedByUserEmail { get; set; }
    public string? ResolvedByUserPictureUrl { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public DateTime CreatedAt { get; set; }

    public List<InventoryReturnItemDto> Items { get; set; } = [];
    public List<InventoryReturnEvidenceDto> EvidenceImages { get; set; } = [];
    public List<Guid> GeneratedInventoryEntryIds { get; set; } = [];
}

public class InventoryReturnItemDto
{
    public Guid InventoryReturnItemId { get; set; }
    public Guid ProductStockId { get; set; }
    public Guid ProductId { get; set; }
    public string ProductCode { get; set; } = default!;
    public string ProductName { get; set; } = default!;
    public Guid UnitMeasureId { get; set; }
    public string UnitMeasureName { get; set; } = default!;
    public string UnitMeasureSymbol { get; set; } = default!;
    public decimal DispatchedQuantity { get; set; }
    public decimal ReturnedQuantity { get; set; }
    public decimal UnitCost { get; set; }
    public string? ConditionNotes { get; set; }
}

public class InventoryReturnEvidenceDto
{
    public Guid ImageId { get; set; }
    public string? ImageUrl { get; set; }
}
