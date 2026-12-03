using MediatR;
using ERP.Core.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Agencies.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.Agencies.v1.Commands;

public class RegisterAgencyCommand : BaseRequest, IRequest<AgencyDto>
{
    public string Name { get; set; } = null!;
}
