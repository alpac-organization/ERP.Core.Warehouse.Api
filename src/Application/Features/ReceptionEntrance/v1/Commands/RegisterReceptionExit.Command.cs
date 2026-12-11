using MediatR;
using System.Text.Json.Serialization;
using ERP.Core.Domain.Entities.Bases;

namespace ERP.Core.Warehouse.Api.Application.Features.ReceptionEntrance.v1.Commands;

public class RegisterReceptionExitCommand : BaseRequest, IRequest<bool>
{
    [JsonIgnore]
    public Guid ReceptionEntranceId { get; set; }

    /// <summary>
    /// Objetivo de salida: "Vehicle", "Container" o "Both".
    /// Obligatorio para Container/ReeferCargo (puede ser ambos a la vez). Para Van/Vehicle se asume Vehicle.
    /// </summary>
    public string? ExitTarget { get; set; }
}
