using ERP.Core.Database.Domain.Enums;

namespace ERP.Core.Warehouse.Api.Application.Features.Rates.v1.Dtos;

public class RateItemInput
{
    public Guid? SourceRateId { get; set; }
    public Guid ServicesCategoryId { get; set; }
    public Guid ChargeItemId { get; set; }
    public Guid? WarehouseId { get; set; }
    public Guid? MerchandiseId { get; set; }
    public Guid? MerchandisePresentationId { get; set; }
    public RateType RateType { get; set; }
    public ValorRateType ValorType { get; set; }
    public BillingPeriod? BillingPeriod { get; set; }
    public DateTime? ValidFrom { get; set; }
    public DateTime? ValidTo { get; set; }
    public decimal? UsdAmount { get; set; }
    public decimal? NioAmount { get; set; }
    public decimal? PercentageValue { get; set; }
}

public class RateDto
{
    public Guid RateId { get; set; }
    public Guid ServicesCategoryId { get; set; }
    public string ServicesCategoryName { get; set; } = null!;
    public Guid ChargeItemId { get; set; }
    public string ChargeItemName { get; set; } = null!;
    public string? ChargeItemCode { get; set; }
    public Guid? WarehouseId { get; set; }
    public string? WarehouseName { get; set; }
    public Guid? MerchandiseId { get; set; }
    public string? MerchandiseName { get; set; }
    public Guid? MerchandisePresentationId { get; set; }
    public string? MerchandisePresentationName { get; set; }
    public RateType RateType { get; set; }
    public ValorRateType ValorType { get; set; }
    public BillingPeriod? BillingPeriod { get; set; }
    public DateTime ValidFrom { get; set; }
    public DateTime? ValidTo { get; set; }
    public decimal? UsdAmount { get; set; }
    public decimal? NioAmount { get; set; }
    public decimal? PercentageValue { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid CreatedByUserId { get; set; }
    public string? CreatedByUserName { get; set; }
}
