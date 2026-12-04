using ERP.Core.Database.Domain.Enums;

namespace ERP.Core.Warehouse.Api.Application.Features.InventoryReturns.v1.Dtos;

public class InventoryReturnDto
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
    public string WorkAreaName { get; set; } = default!;
    public string CostCenterName { get; set; } = default!;
    public string? WarehouseName { get; set; }
    public string RequestedByUserName { get; set; } = default!;
    public int ItemsCount { get; set; }
    public decimal TotalReturnedQuantity { get; set; }
    public DateTime CreatedAt { get; set; }
}
