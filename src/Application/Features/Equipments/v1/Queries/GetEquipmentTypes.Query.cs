using MediatR;
using ERP.Core.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Equipments.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.Equipments.v1.Queries;

public class GetEquipmentTypesQuery : BaseRequest, IRequest<List<EquipmentTypeDto>>
{
}
