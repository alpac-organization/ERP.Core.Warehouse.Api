using ERP.Core.Database.Domain.Entities.Bases;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Warehouse.Api.Application.Features.FuelRequests.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.InventoryStocks.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.SupplyRequests.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.InventoryOutputs.v1.Dtos;

public class GetInventoryOutputDetailDto
{
    public GetSupplyRequestDetailDto? SupplyRequestDetail { get; set; }
    public GetFuelRequestDetailDto? FuelRequestDetail { get; set; }

    public List<InventoryOutputStockInformationDto> InventoryStockInformations { get; set; } = [];
    public List<KardexDto> KardexMovements { get; set; } = [];
    public string? DispatchedByUserName { get; set; }
    public DateTime? DispatchedAt { get; set; }
    public string? DispatchedJustification { get; set; }

}

public class InventoryOutputStockInformationDto
{
    public Guid InventoryStockId { get; set; }
    public Guid ProductId { get; set; }
    public decimal AvailableQuantity { get; set; }
    public decimal WeightedAverageCost { get; set; }
    public ProductStockStatus Status { get; set; }
    public Guid UnitMeasureId { get; set; }
    public decimal ReservedQuantity { get; set; }
    public decimal RealAvailableQuantity { get; set; }
    public string? UnitMeasureName { get; set; }
    public string? UnitMeasureSymbol { get; set; }
}