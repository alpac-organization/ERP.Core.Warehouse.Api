using MediatR;
using ERP.Core.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Consignees.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.Consignees.v1.Commands;

public class RegisterConsigneeCommand : BaseRequest, IRequest<ConsigneeDto>
{
    public string Name { get; set; } = null!;
}
