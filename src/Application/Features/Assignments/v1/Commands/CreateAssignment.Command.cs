using MediatR;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Domain.Entities.Bases;

namespace ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Commands
{
    public class CreateAssignmentCommand : BaseRequest, IRequest<Unit>
    {
        public Guid OperationalOrderId { get; set; }
        public Guid? WarehouseId { get; set; }
        public string? Observations { get; set; }
        public Guid? MerchandiseId { get; set; }
        public Guid? MerchandisePresentationId { get; set; }
        public string? MerchandiseDescription { get; set; }
        public DestinationType? DestinationType { get; set; }

        public decimal? MerchandiseQuantity { get; set; }
        public decimal? MerchandiseWeight { get; set; }
        public decimal? MerchandisePackageCount { get; set; }

        /// <summary>
        /// Consignatario/cliente de la DUCA dueño de esta mercancía/asignación.
        /// Obligatorio si la DUCA tiene varios consignatarios; si tiene uno, se infiere automáticamente.
        /// </summary>
        public Guid? OperationalOrderConsigneeId { get; set; }

        public bool HasAssignedMachinery { get; set; } = false;
        public bool HasAssignedCollaborators { get; set; } = false;
        public bool? HasOutsourcedCrew { get; set; }
        public bool? HasOutsourcedMachinery { get; set; }

        public int? OutsourcedCrewCount { get; set; }
        public string? OutsourcedMachinerySupplier { get; set; }


        public List<AssignedMachinery> AssignedMachineries { get; set; } = [];
        public List<AssignedCollaborator> AssignedCollaborators { get; set; } = [];
    }

    public class AssignedMachinery
    {
        public string? Concept { get; set; }
        public Guid MachineryId { get; set; }
    }

    public class AssignedCollaborator
    {
        public Guid CollaboratorId { get; set; }
        public AssignmentCollaboratorsRoles Role { get; set; }
    }
}