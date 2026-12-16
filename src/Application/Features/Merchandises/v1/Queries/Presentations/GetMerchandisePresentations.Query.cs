using MediatR;
using ERP.Core.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Queries.Presentations;

public class GetMerchandisePresentationsQuery : BaseRequest, IRequest<List<MerchandisePresentationDto>>
{
    public Guid MerchandiseId { get; set; }
    public string? Search { get; set; }
}
