using MediatR;
using System.Text.Json.Serialization;
using ERP.Core.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Commands.Presentations;

public class UpdateMerchandisePresentationCommand : BaseRequest, IRequest<MerchandisePresentationDto>
{
    [JsonIgnore]
    public Guid MerchandiseId { get; set; }
    [JsonIgnore]
    public Guid MerchandisePresentationId { get; set; }
    public string Name { get; set; } = null!;
}
