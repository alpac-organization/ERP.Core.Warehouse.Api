using MediatR;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Queries;

public class GetMerchandisesQuery : BaseRequest, IRequest<List<MerchandiseDto>>
{
    public string? Search { get; set; }
    public MerchandiseCategory? Category { get; set; }
}
