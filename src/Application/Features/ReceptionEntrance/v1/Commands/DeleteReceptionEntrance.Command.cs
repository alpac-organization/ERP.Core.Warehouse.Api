using System.Text.Json.Serialization;
using ERP.Core.Domain.Entities.Bases;
using MediatR;

namespace ERP.Core.Warehouse.Api.Application.Features.ReceptionEntrance.v1.Commands;

public class DeleteReceptionEntranceCommand : BaseRequest, IRequest<bool>
{
    [JsonIgnore]
    public Guid ReceptionEntranceId { get; set; }
}
