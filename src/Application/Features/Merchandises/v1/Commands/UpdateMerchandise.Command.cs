using MediatR;
using System.Text.Json.Serialization;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Commands;

public class UpdateMerchandiseCommand : BaseRequest, IRequest<MerchandiseIdResult>
{
    [JsonIgnore]
    public Guid MerchandiseId { get; set; }

    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public MerchandiseCategory? Category { get; set; }
    public bool IsActive { get; set; } = true;
}
