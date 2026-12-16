namespace ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Dtos;

public class MerchandisePresentationDto
{
    public Guid MerchandiseId { get; set; }
    public Guid MerchandisePresentationId { get; set; }
    public string Name { get; set; } = null!;
}
