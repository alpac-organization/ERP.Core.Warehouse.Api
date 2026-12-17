using ERP.Core.Database.Domain.Enums;

namespace ERP.Core.Warehouse.Api.Application.Features.InventoryAdjustments.v1.Dtos
{
    public class CreateInventoryAdjustmentRequestResponse
    {
        public Guid InventoryAdjustmentRequestId { get; set; }
        public string Code { get; set; } = null!;
    }

    public class ReviewInventoryAdjustmentRequestResponse
    {
        public Guid InventoryAdjustmentRequestId { get; set; }
        public InventoryAdjustmentStatus Status { get; set; }
        public Guid? InventoryEntryId { get; set; }
        public Guid? InventoryOutputId { get; set; }
        public Guid? KardexId { get; set; }
        public Guid? DeductionId { get; set; }
    }

    public class InventoryAdjustmentRequestDto
    {
        public Guid InventoryAdjustmentRequestId { get; set; }
        public string Code { get; set; } = null!;

        public Guid PhysicalCountId { get; set; }
        public Guid PhysicalCountLineId { get; set; }
        public PhysicalCountType CountType { get; set; }

        public Guid BranchId { get; set; }
        public string? BranchName { get; set; }
        public Guid WorkAreaId { get; set; }
        public string? WorkAreaName { get; set; }
        public Guid CostCenterId { get; set; }
        public string? CostCenterName { get; set; }

        public Guid ProductId { get; set; }
        public string? ProductCode { get; set; }
        public string? ProductName { get; set; }
        public string? UnitMeasure { get; set; }

        public decimal SystemQuantity { get; set; }
        public decimal PhysicalQuantity { get; set; }
        public decimal AdjustmentQuantity { get; set; }
        public bool IsSurplus { get; set; }

        public decimal UnitCost { get; set; }
        public decimal TotalCost { get; set; }

        public InventoryAdjustmentReason Reason { get; set; }
        public InventoryAdjustmentDeductibleType? DeductibleType { get; set; }
        public InventoryAdjustmentStatus Status { get; set; }
        public string Justification { get; set; } = null!;

        public Guid? CollaboratorId { get; set; }
        public string? CollaboratorName { get; set; }
        public string? CollaboratorIdentification { get; set; }
        public string? CollaboratorPictureUrl { get; set; }
        public string? ChargeJustification { get; set; }
        public bool ApplyPayrollDeduction { get; set; }
        public int? NumberFortnights { get; set; }
        public decimal? DeductionAmount { get; set; }
        public Guid? DeductionId { get; set; }

        public string? RequestedByName { get; set; }
        public string? RequestedByPictureUrl { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? ReviewedByName { get; set; }
        public string? ReviewedByPictureUrl { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public string? ReviewComments { get; set; }

        public Guid? InventoryEntryId { get; set; }
        public string? InventoryEntryCode { get; set; }
        public Guid? InventoryOutputId { get; set; }
        public string? InventoryOutputCode { get; set; }
        public Guid? KardexId { get; set; }
    }
}
