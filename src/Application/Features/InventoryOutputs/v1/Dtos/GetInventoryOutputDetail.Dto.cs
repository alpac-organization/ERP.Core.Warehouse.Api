using ERP.Core.Database.Domain.Entities.Bases;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Warehouse.Api.Application.Features.FuelRequests.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.InventoryEntries.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.SupplyRequests.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.InventoryOutputs.v1.Dtos;

public class GetInventoryOutputDetailDto
{
    public GetSupplyRequestDetailDto? SupplyRequestDetail { get; set; }
    public GetFuelRequestDetailDto? FuelRequestDetail { get; set; }

    public List<InventoryOutputStockInformationDto> InventoryStockInformations { get; set; } = [];
    public List<InventoryOutputReturnSummaryDto> Returns { get; set; } = [];
    public List<InventoryEntryEvidenceImageDto> EvidenceImages { get; set; } = [];
    public string? Observations { get; set; }
    public string? RequestedByUserEmail { get; set; }
    public string? RequestedByUserPictureUrl { get; set; }
    public string? ApprovedByUserEmail { get; set; }
    public string? ApprovedByUserPictureUrl { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public string? DispatchedByUserName { get; set; }
    public string? DispatchedByUserEmail { get; set; }
    public string? DispatchedByUserPictureUrl { get; set; }
    public DateTime? DispatchedAt { get; set; }
    public string? DispatchedJustification { get; set; }

}

public class InventoryOutputStockInformationDto
{
    public Guid InventoryStockId { get; set; }
    public Guid ProductId { get; set; }
    public string? ProductCode { get; set; }
    public decimal AvailableQuantity { get; set; }
    public decimal WeightedAverageCost { get; set; }
    public ProductStockStatus Status { get; set; }
    public Guid UnitMeasureId { get; set; }
    public decimal ReservedQuantity { get; set; }
    public decimal RealAvailableQuantity { get; set; }
    public decimal DispatchedQuantity { get; set; }
    public decimal ReturnedQuantity { get; set; }
    public decimal UsedQuantity { get; set; }
    public string? UnitMeasureName { get; set; }
    public string? UnitMeasureSymbol { get; set; }
}

public class InventoryOutputReturnSummaryDto
{
    public Guid InventoryReturnId { get; set; }
    public string Code { get; set; } = default!;
    public InventoryReturnReason Reason { get; set; }
    public InventoryReturnStatus Status { get; set; }
    public InventoryReturnResolutionType? ResolutionType { get; set; }
    public decimal TotalReturnedQuantity { get; set; }
    public string? UnitMeasureName { get; set; }
    public string? UnitMeasureSymbol { get; set; }
    public string RequestedByUserName { get; set; } = default!;
    public string? RequestedByUserEmail { get; set; }
    public string? RequestedByUserPictureUrl { get; set; }
    public string? ApprovedByUserName { get; set; }
    public string? ApprovedByUserEmail { get; set; }
    public string? ApprovedByUserPictureUrl { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public DateTime CreatedAt { get; set; }
}