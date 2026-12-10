namespace ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Dtos;

public class CustomerCostCenterDto
{
    public Guid CostCenterId { get; set; }
    public string? CostCenterCode { get; set; }
    public string? CostCenterName { get; set; }
}
