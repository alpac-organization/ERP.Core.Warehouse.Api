using MediatR;

using ERP.Core.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.ProductPresentations.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.ProductPresentations.v1.Queries;

public class GetProductPresentationsQuery : BaseRequest, IRequest<List<ProductPresentationDto>>
{
    public Guid? MerchandiseId { get; set; }
    public string? Search { get; set; }
}
