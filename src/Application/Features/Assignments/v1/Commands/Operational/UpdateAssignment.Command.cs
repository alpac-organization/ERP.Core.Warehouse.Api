using MediatR;
using ERP.Core.Domain.Entities.Bases;
using System.Text.Json.Serialization;
using ERP.Core.Database.Domain.Enums;

namespace ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Commands.Operational
{
    public class UpdateAssignmentCommand : BaseRequest, IRequest<Unit>
    {
        [JsonIgnore]
        public Guid AssignmentId { get; set; }

        [JsonIgnore]
        public Guid OperationalOrderId { get; set; }

        public string? Observations { get; set; }

        public List<UpdateAssignmentMerchandiseCommand>? Merchandises { get; set; }
    }

    public class UpdateAssignmentMerchandiseCommand : CreateAssignmentMerchandiseCommand
    {
        public Guid? AssignmentMerchandiseId { get; set; }
        public bool IsDeleted { get; set; } = false;
    }

}
