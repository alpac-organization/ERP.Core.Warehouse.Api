using System.Text.Json.Serialization;
using MediatR;
using ERP.Core.Domain.Entities.Bases;

namespace ERP.Core.Warehouse.Api.Application.Features.ServicesCategories.v1.Commands;

public class DeleteServicesCategoryCommand : BaseRequest, IRequest<bool>
{
    [JsonIgnore]
    public Guid ServicesCategoryId { get; set; }
}
