using MediatR;
using ERP.Core.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Dtos.Warehouse;

namespace ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Queries.Warehouse
{
    public class GetMerchandiseLocationDetailsQuery : BaseRequest, IRequest<MerchandiseLocationDetailsDto>
    {
        public string? AssignmentCode { get; set; } 
    }
}