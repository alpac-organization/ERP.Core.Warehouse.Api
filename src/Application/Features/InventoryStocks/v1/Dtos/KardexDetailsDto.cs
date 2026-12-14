using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Bases;

namespace ERP.Core.Warehouse.Api.Application.Features.InventoryStocks.v1.Dtos
{
    public class KardexDetailsDto : KardexDto
    {
        public decimal PreviousUnits { get; set; }
        public decimal PreviousKardex { get; set; }

        public UserInformation? MovementByUserInformation { get; set; }

        // Entrada de inventario + Orden de compra + Solicitud de compra origen
        public DateOnly? InvoiceDate { get; set; }
        public EntryStatus? InventoryEntryStatus { get; set; }
        public DateTime? InventoryEntryCreatedAt { get; set; }
        public string? EntryObservations { get; set; }
        public UserInformation? EntryProcessedByUserInformation { get; set; }

        public string? PurchaseOrderCode { get; set; }
        public PurchaseOrderStatus? PurchaseOrderStatus { get; set; }
        public DateTime? PurchaseOrderCreatedAt { get; set; }
        public string? SupplierName { get; set; }
        public UserInformation? PurchaseOrderProcessedByUserInformation { get; set; }

        public PurchaseRequestStatus? PurchaseRequestStatus { get; set; }
        public PurchaseRequestType? PurchaseRequestType { get; set; }
        public string? PurchaseRequestConcept { get; set; }
        public DateOnly? PurchaseRequestDate { get; set; }
        public DateOnly? PurchaseRequestRevisionDate { get; set; }
        public UserInformation? PurchaseRequestRequestedByUserInformation { get; set; }
        public UserInformation? PurchaseRequestApprovedByUserInformation { get; set; }
        public UserInformation? PurchaseRequestAccountingReviewerUserInformation { get; set; }
        public UserInformation? PurchaseRequestManagementReviewerUserInformation { get; set; }

        // Salida de inventario + Solicitud de salida de insumos/combustible origen
        public InventoryOutputsStatus? InventoryOutputStatus { get; set; }
        public DateTime? InventoryOutputCreatedAt { get; set; }
        public string? InventoryOutputObservations { get; set; }
        public string? ReasonRemovalDescription { get; set; }
        public UserInformation? OutputDispatchedByUserInformation { get; set; }
        public DateTime? OutputDispatchedAt { get; set; }
        public string? DispatchedJustification { get; set; }

        public OutflowStatus? OutputRequestStatus { get; set; }
        public DateTime? OutputRequestCreatedAt { get; set; }
        public string? OutputRequestJustification { get; set; }
        public string? OutputRequestWorkAreaName { get; set; }
        public string? OutputRequestCostCenterName { get; set; }
        public UserInformation? OutputRequestRequestedByUserInformation { get; set; }
        public UserInformation? OutputRequestApprovedByUserInformation { get; set; }
    }
}
