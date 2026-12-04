using MediatR;
using System.Text.Json.Serialization;

using ERP.Core.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Rates.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.Rates.v1.Commands;

public class RegisterRatesCommand : BaseRequest, IRequest<RateIdsResult>
{
    [JsonIgnore]
    public Guid? CustomerId { get; set; }

    /// <summary>
    /// Copia todas las tarifas generales activas del rubro indicado (o de todos si no se filtra).
    /// Solo aplica al endpoint de tarifas de cliente.
    /// </summary>
    public bool ApplyAllGeneral { get; set; }

    /// <summary>
    /// Filtro opcional de rubro para <see cref="ApplyAllGeneral"/>.
    /// </summary>
    public Guid? ChargeItemId { get; set; }

    /// <summary>
    /// Filtro opcional de presentación para <see cref="ApplyAllGeneral"/>.
    /// </summary>
    public Guid? ProductPresentationId { get; set; }

    public List<RateItemInput> Rates { get; set; } = [];
}
