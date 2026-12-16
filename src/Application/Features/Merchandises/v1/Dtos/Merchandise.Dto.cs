using ERP.Core.Database.Domain.Enums;

namespace ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Dtos;

public class MerchandiseDto
{
    public Guid MerchandiseId { get; set; }
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public MerchandiseCategory? Category { get; set; }
    public bool IsActive { get; set; }
}

public class MerchandiseIdResult
{
    public Guid MerchandiseId { get; set; }
}
