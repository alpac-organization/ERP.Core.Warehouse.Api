using MediatR;
using System.Text.Json.Serialization;
using ERP.Core.Domain.Entities.Bases;

namespace ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Commands.Presentations;

public class RegisterMerchandisePresentationsCommand : BaseRequest, IRequest<Unit>
{
    [JsonIgnore]
    public Guid MerchandiseId { get; set; }
    public List<MerchandisePresentationInput> Presentations { get; set; } = [];
}

public class MerchandisePresentationInput
{
    public string Name { get; set; } = null!;
}
