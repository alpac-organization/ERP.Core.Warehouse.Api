using MediatR;
using System.Text.Json.Serialization;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Rates.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.Rates.v1.Queries;

public class GetRatesQuery : BaseRequest, IRequest<List<RateDto>>
{
    [JsonIgnore]
    public Guid? CustomerId { get; set; }

    public Guid? ServicesCategoryId { get; set; }
    public Guid? ChargeItemId { get; set; }
    public RateType? RateType { get; set; }
    public Guid? MerchandisePresentationId { get; set; }
    public string? Search { get; set; }
}
