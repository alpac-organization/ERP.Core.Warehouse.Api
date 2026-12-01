using System.Text.Json.Serialization;
using MediatR;
using ERP.Core.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.ChargeItems.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.ChargeItems.v1.Commands;

public class RegisterChargeItemCommand : BaseRequest, IRequest<ChargeItemIdResult>
{
    [JsonIgnore]
    public Guid ServicesCategoryId { get; set; }
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
}
