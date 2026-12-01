using MediatR;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.ServicesCategories.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.ServicesCategories.v1.Queries;

public class GetServicesCategoriesQuery : BaseRequest, IRequest<PagedResponse<ServicesCategoryDto>>
{
    public int PageSize { get; set; }
    public int PageNumber { get; set; }
    public ServicesType? ServiceType { get; set; }
    public string? Search { get; set; }
}
