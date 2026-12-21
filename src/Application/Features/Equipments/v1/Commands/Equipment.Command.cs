using MediatR;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Domain.Entities.Bases;

namespace ERP.Core.Warehouse.Api.Application.Features.Equipments.v1.Commands;

public class EquipmentCommand : BaseRequest, IRequest<Unit>
{
    public Guid BranchId { get; set; }
    public Guid EquipmentTypeId { get; set; }

    public string Brand { get; set; } = null!;
    public string Code { get; set; } = null!;
    public short Year { get; set; }
    public string Model { get; set; } = null!;
    public string SerialNumber { get; set; } = null!;
    public string? LicensePlate { get; set; }
    public string? Color { get; set; }
    public decimal? TankCapacityLiters { get; set; }

    public List<FuelType> FuelTypes { get; set; } = [];
}