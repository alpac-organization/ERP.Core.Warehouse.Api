using MediatR;
using ERP.Core.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Dtos.Operational;

namespace ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Queries.Operational
{
    public class GetAssignmentDetailsQuery : BaseRequest, IRequest<AssignmentOperationalDetailsDto>
    {
        public Guid AssignmentId { get; set; }
    }
}