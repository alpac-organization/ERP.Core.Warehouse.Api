using MediatR;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Commands;

public class RegisterMerchandiseCommand : BaseRequest, IRequest<MerchandiseIdResult>
{
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public MerchandiseCategory? Category { get; set; }
}
