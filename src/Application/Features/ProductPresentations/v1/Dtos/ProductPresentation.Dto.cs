namespace ERP.Core.Warehouse.Api.Application.Features.ProductPresentations.v1.Dtos;

public class ProductPresentationDto
{
    public Guid MerchandisePresentationId { get; set; }
    public Guid MerchandiseId { get; set; }
    public string Name { get; set; } = null!;
}
