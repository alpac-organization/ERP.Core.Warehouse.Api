using MediatR;
using System.Text.Json.Serialization;

using ERP.Core.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Rates.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.Rates.v1.Commands;

public class RegisterRatesCommand : BaseRequest, IRequest<Unit>
{
    [JsonIgnore]
    public Guid? CustomerId { get; set; }

    public List<RateItemInput> Rates { get; set; } = [];
}
