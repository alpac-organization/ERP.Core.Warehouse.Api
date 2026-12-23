using ERP.Core.Database.Domain.Enums;

namespace ERP.Core.Warehouse.Api.Application.Features.SupplyRequests.v1.Dtos;

public class GetSupplyRequestDto
{
    public Guid SupplyRequestId { get; set; }
    public string SupplyRequestCode { get; set; } = null!;
    public string PoCode { get; set; } = null!;
    public ReasonUse ReasonUse { get; set; }
    public string? Justification { get; set; }
    public OutflowStatus OutflowStatus { get; set; }
    public Guid RequestedByUserId { get; set; }
    public string RequestedByUserName { get; set; } = null!;
    public string? RequestedByUserEmail { get; set; }
    public string? RequestedByUserPictureUrl { get; set; }
    public string WorkAreaName { get; set; } = null!;
    public string? CostCenterName { get; set; }
    public string WarehouseCode { get; set; } = null!;
    public DateTime CreatedAt { get; set; }

    public int ItemsCount { get; set; }
    public bool CanGenerateReturn { get; set; }
}