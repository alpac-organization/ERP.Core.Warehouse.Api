using ERP.Core.Database.Domain.Enums;

namespace ERP.Core.Warehouse.Api.Application.Features.Equipments.v1.Dtos;

public class EquipmentFuelTypeDto
{
    public FuelType FuelType { get; set; }
    public bool IsPrimary { get; set; }
}

public class EquipmentTypeDto
{
    public Guid EquipmentTypeId { get; set; }
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    public bool RequiresPlate { get; set; }
    public bool TracksOdometer { get; set; }
    public bool TracksHourmeter { get; set; }
}

public class EquipmentDto
{
    public Guid EquipmentId { get; set; }
    public string EquipmentBrand { get; set; } = null!;
    public string EquipmentModel { get; set; } = null!;
    public string EquipmentCode { get; set; } = null!;
    public string SerialNumber { get; set; } = null!;
    public string? LicensePlate { get; set; }
    public short Year { get; set; }
    public string? EquipmentColor { get; set; }
    public decimal? TankCapacityLiters { get; set; }
    public EquipmentStatus Status { get; set; }

    public Guid EquipmentTypeId { get; set; }
    public string EquipmentTypeCode { get; set; } = null!;
    public string EquipmentTypeName { get; set; } = null!;
    public bool RequiresPlate { get; set; }
    public bool TracksOdometer { get; set; }
    public bool TracksHourmeter { get; set; }

    public List<EquipmentFuelTypeDto> FuelTypes { get; set; } = [];

    public Guid BranchId { get; set; }
    public string BranchCode { get; set; } = null!;
    public string BranchName { get; set; } = null!;

    // Auditoría
    public string? CreatedByUserName { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? UpdatedByUserName { get; set; }
    public DateTime? UpdatedAt { get; set; }
}