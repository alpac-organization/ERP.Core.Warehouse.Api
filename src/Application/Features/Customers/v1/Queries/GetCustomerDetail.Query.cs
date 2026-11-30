using MediatR;
using ERP.Core.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Queries;

public class GetCustomerDetailQuery : BaseRequest, IRequest<CustomerDetail>
{
    public Guid CustomerId { get; set; }
}
