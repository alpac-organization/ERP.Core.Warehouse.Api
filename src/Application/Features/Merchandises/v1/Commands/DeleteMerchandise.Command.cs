using MediatR;
using System.Text.Json.Serialization;
using ERP.Core.Domain.Entities.Bases;

namespace ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Commands;

public class DeleteMerchandiseCommand : BaseRequest, IRequest<bool>
{
    [JsonIgnore]
    public Guid MerchandiseId { get; set; }
}
