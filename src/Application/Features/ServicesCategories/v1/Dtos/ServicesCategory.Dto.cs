using ERP.Core.Database.Domain.Enums;

namespace ERP.Core.Warehouse.Api.Application.Features.ServicesCategories.v1.Dtos;

public class ServicesCategoryDto
{
    public Guid ServicesCategoryId { get; set; }
    public ServicesType ServiceType { get; set; }
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class ServicesCategoryIdResult
{
    public Guid ServicesCategoryId { get; set; }
}
