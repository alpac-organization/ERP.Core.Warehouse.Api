using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Dtos.Operational;
using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Dtos.Warehouse;

namespace ERP.Core.Warehouse.Api.Application.Features.FuelRequests.v1.Dtos;

public class GetFuelRequestDetailDto : GetFuelRequestDto
{
    public WorkAreaInformation WorkAreaInformation { get; set; } = default!;
    public CostCenterInformation CostCenterInformation { get; set; } = default!;
    public BranchInformation BranchInformation { get; set; } = default!;
    public WarehouseInformation WarehouseInformation { get; set; } = default!;
    public EquipmentInformation EquipmentInformation { get; set; } = default!;
    public CustomerInformation CustomerInformation { get; set; } = default!;
    public string? ApprovedByUserChiefName { get; set; }
    public string? AnnulledByUserChiefName { get; set; }
    public Guid ProductStockId { get; set; }
    public string Justification { get; set; } = null!;
    public string ProductStockName { get; set; } = null!;
    public decimal RequestedQuantity { get; set; }
    public string UnitMeasureSymbol { get; set; } = null!;

    public decimal RequestedQuantityLitters { get; set; }
    public decimal? Mileage { get; set; }
    public decimal? EngineHours { get; set; }

    public decimal? PreviousMileage { get; set; }
    public decimal? PreviousEngineHours { get; set; }

    // Datos de salida y devolución para el solicitante
    public Guid? InventoryOutputId { get; set; }
    public string? InventoryOutputCode { get; set; }
    public InventoryOutputsStatus? InventoryOutputStatus { get; set; }
    public DateTime? DispatchedAt { get; set; }
    public decimal ReturnedQuantity { get; set; }
    public decimal RemainingReturnableQuantity { get; set; }
}