using MediatR;
using ERP.Core.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Queries;

public class GetMerchandiseByIdQuery : BaseRequest, IRequest<MerchandiseDto>
{
    public Guid MerchandiseId { get; set; }
}
