using System.Text.Json.Serialization;
using ERP.Core.Domain.Entities.Bases;
using MediatR;

namespace ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Commands;

public class DeleteCustomerCommand : BaseRequest, IRequest<bool>
{
    [JsonIgnore]
    public Guid CustomerId { get; set; }
}
