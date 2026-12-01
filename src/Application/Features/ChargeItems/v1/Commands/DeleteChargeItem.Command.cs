using System.Text.Json.Serialization;
using MediatR;
using ERP.Core.Domain.Entities.Bases;

namespace ERP.Core.Warehouse.Api.Application.Features.ChargeItems.v1.Commands;

public class DeleteChargeItemCommand : BaseRequest, IRequest<bool>
{
    [JsonIgnore]
    public Guid ServicesCategoryId { get; set; }

    [JsonIgnore]
    public Guid ChargeItemId { get; set; }
}
