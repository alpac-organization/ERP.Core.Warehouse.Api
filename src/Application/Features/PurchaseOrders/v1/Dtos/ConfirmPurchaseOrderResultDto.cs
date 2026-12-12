namespace ERP.Core.Warehouse.Api.Application.Features.PurchaseOrders.v1.Dtos
{
    public class ConfirmPurchaseOrderResultDto
    {
        public Guid PurchaseOrderId { get; set; }
        public string? PurchaseOrderCode { get; set; }
        public bool IsPartial { get; set; }
        public Guid? SubPurchaseRequestId { get; set; }
        public string? SubPurchaseRequestCode { get; set; }
        public bool InventoryEntryGenerated { get; set; }
        public Guid? InventoryEntryId { get; set; }
        public string? InventoryEntryCode { get; set; }
    }
}
