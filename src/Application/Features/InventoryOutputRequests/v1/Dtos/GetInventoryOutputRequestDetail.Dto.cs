using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Dtos.Operational;
using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Dtos.Warehouse;
using ERP.Core.Warehouse.Api.Application.Features.SupplyRequests.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.InventoryOutputRequests.v1.Dtos;

public class GetInventoryOutputRequestDetailDto : GetInventoryOutputRequestDto
{
    public WorkAreaInformation WorkAreaInformation { get; set; } = default!;
    public CostCenterInformation CostCenterInformation { get; set; } = default!;
    public BranchInformation BranchInformation { get; set; } = default!;
    public WarehouseInformation? WarehouseInformation { get; set; }
    public OperationalOrderInformation? OperationalOrderInformation { get; set; }
    public EquipmentInformation? EquipmentInformation { get; set; }
    public CustomerInformation? CustomerInformation { get; set; }
    public string? DucaOrTransportOrder { get; set; }

    public List<ItemDetail> Items { get; set; } = [];

    // Campos directos para vista/PDF de combustible (primer ítem)
    public Guid? ProductStockId { get; set; }
    public string? ProductStockName { get; set; }
    public decimal RequestedQuantity { get; set; }
    public decimal RequestedQuantityLitters { get; set; }
    public string? UnitMeasureSymbol { get; set; }
    public decimal? Mileage { get; set; }
    public decimal? EngineHours { get; set; }
    public decimal? PreviousMileage { get; set; }
    public decimal? PreviousEngineHours { get; set; }
    public decimal ReturnedQuantity { get; set; }
    public decimal RemainingReturnableQuantity { get; set; }

    public string? ApprovedByUserChiefName { get; set; }
    public string? ApprovedByUserChiefPictureUrl { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public string? AnnulledByUserChiefName { get; set; }

    public Guid? InventoryOutputId { get; set; }
    public string? InventoryOutputCode { get; set; }
    public InventoryOutputsStatus? InventoryOutputStatus { get; set; }
    public DateTime? DispatchedAt { get; set; }
}
