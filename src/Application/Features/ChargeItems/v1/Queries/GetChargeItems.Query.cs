using System.Text.Json.Serialization;
using MediatR;
using ERP.Core.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.ChargeItems.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.ChargeItems.v1.Queries;

public class GetChargeItemsQuery : BaseRequest, IRequest<PagedResponse<ChargeItemDto>>
{
    [JsonIgnore]
    public Guid ServicesCategoryId { get; set; }
    public int PageSize { get; set; }
    public int PageNumber { get; set; }
    public string? Search { get; set; }
}
