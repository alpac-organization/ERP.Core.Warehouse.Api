namespace ERP.Core.Warehouse.Api.Application.Features.ChargeItems.v1.Dtos;

public class ChargeItemDto
{
    public Guid ChargeItemId { get; set; }
    public string ServicesCategoryCode { get; set; } = null!;
    public string ServicesCategoryName { get; set; } = null!;
    public string ChargeItemCode { get; set; } = null!;
    public string ChargeItemName { get; set; } = null!;
    public string? Description { get; set; }
}

public class ChargeItemIdResult
{
    public Guid ChargeItemId { get; set; }
}
