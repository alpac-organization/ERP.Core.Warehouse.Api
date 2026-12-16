using System.Text.Json.Serialization;
using MediatR;
using ERP.Core.Domain.Entities.Bases;

namespace ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Commands.Presentations;

public class DeleteMerchandisePresentationCommand : BaseRequest, IRequest<bool>
{
    [JsonIgnore]
    public Guid MerchandiseId { get; set; }
    [JsonIgnore]
    public Guid MerchandisePresentationId { get; set; }
}
