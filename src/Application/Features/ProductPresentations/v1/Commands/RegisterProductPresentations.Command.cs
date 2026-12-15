using MediatR;

using ERP.Core.Domain.Entities.Bases;

namespace ERP.Core.Warehouse.Api.Application.Features.ProductPresentations.v1.Commands;

public class RegisterProductPresentationsCommand : BaseRequest, IRequest<Unit>
{
    public Guid MerchandiseId { get; set; }
    public List<ProductPresentationInput> Presentations { get; set; } = [];
}

public class ProductPresentationInput
{
    public string Name { get; set; } = null!;
}
