using MediatR;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.ServicesCategories.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.ServicesCategories.v1.Commands;

public class RegisterServicesCategoryCommand : BaseRequest, IRequest<ServicesCategoryIdResult>
{
    public ServicesType ServiceType { get; set; }
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
}
