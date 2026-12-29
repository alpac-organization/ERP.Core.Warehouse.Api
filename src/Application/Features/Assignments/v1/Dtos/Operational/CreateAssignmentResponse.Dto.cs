namespace ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Dtos.Operational
{
    public class CreateAssignmentResponseDto
    {
        public Guid AssignmentId { get; set; }
        public Guid OperationalOrderId { get; set; }
    }
}
