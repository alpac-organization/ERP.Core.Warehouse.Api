using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Dtos.Operational;
using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Dtos.Warehouse;

namespace ERP.Core.Warehouse.Api.Application.Features.SupplyRequests.v1.Dtos;

public class GetSupplyRequestDetailDto : GetSupplyRequestDto
{
    public WorkAreaInformation WorkAreaInformation { get; set; } = default!;
    public CostCenterInformation CostCenterInformation { get; set; } = default!;
    public BranchInformation BranchInformation { get; set; } = default!;
    public WarehouseInformation WarehouseInformation { get; set; } = default!;
    public OperationalOrderInformation OperationalOrderInformation { get; set; } = default!;
    public List<ItemDetail> Items { get; set; } = [];
    public string? ApprovedByUserChiefName { get; set; }
    public string? ApprovedByUserChiefPictureUrl { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public string? AnnulledByUserChiefName { get; set; }

    // Info del flujo manual (Equipment, Customer, Duca/Transport)
    public EquipmentInformation? EquipmentInformation { get; set; }
    public CustomerInformation? CustomerInformation { get; set; }
    public string? DucaOrTransportOrder { get; set; }

    // Datos de salida y devolución para el solicitante
    public Guid? InventoryOutputId { get; set; }
    public string? InventoryOutputCode { get; set; }
    public InventoryOutputsStatus? InventoryOutputStatus { get; set; }
    public DateTime? DispatchedAt { get; set; }
}

public class ItemDetail
{
    public Guid SupplyRequestItemId { get; set; }
    public Guid ProductStockId { get; set; }
    public string ProductStockName { get; set; } = null!;
    public string? ProductCode { get; set; }
    public decimal Amount { get; set; }
    public decimal ReturnedQuantity { get; set; }
    public decimal RemainingReturnableQuantity { get; set; }
    public string? UnitMeasureSymbol { get; set; }
    public string? UnitMeasureName { get; set; }
    public string? CostCenterName { get; set; }
    public ProductStockStatus Status { get; set; }
    public EquipmentInformation? EquipmentInformation { get; set; }
    public decimal? MileageKm { get; set; }
    public decimal? EngineHours { get; set; }
}