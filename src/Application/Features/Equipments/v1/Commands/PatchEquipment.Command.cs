using MediatR;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Domain.Entities.Bases;
using System.Text.Json.Serialization;

namespace ERP.Core.Warehouse.Api.Application.Features.Equipments.v1.Commands;

public class PatchEquipmentCommand : BaseRequest, IRequest<Unit>
{
    [JsonIgnore]
    public Guid EquipmentId { get; set; }

    public Guid? BranchId { get; set; }
    public Guid? EquipmentTypeId { get; set; }

    public string? Brand { get; set; }
    public string? Code { get; set; }
    public short? Year { get; set; }
    public string? Model { get; set; }
    public string? SerialNumber { get; set; }
    public string? LicensePlate { get; set; }
    public string? Color { get; set; }
    public decimal? TankCapacityLiters { get; set; }

    public EquipmentStatus? Status { get; set; }
    public List<FuelType>? FuelTypes { get; set; }
}