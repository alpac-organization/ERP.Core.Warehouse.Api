using ERP.Core.Database.Domain.Enums;

namespace ERP.Core.Warehouse.Api.Application.Features.InventoryOutputRequests.v1.Dtos;

public class GetInventoryOutputRequestDto
{
    public Guid InventoryOutputRequestId { get; set; }
    public string Code { get; set; } = null!;
    public OutputRequestType RequestType { get; set; }

    // Compatibilidad directa con tablas de Insumos y Combustible
    public Guid SupplyRequestId { get; set; }
    public string SupplyRequestCode { get; set; } = null!;
    public Guid FuelRequestId { get; set; }
    public string FuelRequestCode { get; set; } = null!;
    public string? PoCode { get; set; }

    public ReasonUse ReasonUse { get; set; }
    public string? Justification { get; set; }
    public OutflowStatus OutflowStatus { get; set; }

    public Guid RequestedByUserId { get; set; }
    public string RequestedByUserName { get; set; } = null!;
    public string? RequestedByUserEmail { get; set; }
    public string? RequestedByUserPictureUrl { get; set; }

    public string? WorkAreaName { get; set; }
    public string? CostCenterName { get; set; }
    public string? WarehouseCode { get; set; }

    public string? EquipmentCode { get; set; }
    public string? EquipmentBrand { get; set; }
    public string? EquipmentModel { get; set; }

    public int ItemsCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool CanGenerateReturn { get; set; }
}
