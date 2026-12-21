using MediatR;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Domain.Entities.Bases;

namespace ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Commands.Operational
{
    public class CreateAssignmentCommand : BaseRequest, IRequest<Unit>
    {
        public Guid OperationalOrderId { get; set; }
        public Guid? OperationalOrderConsigneeId { get; set; }
        public string? Observations { get; set; }

        // Lista de mercaderías del cliente (cada una con su almacén/recursos)
        public List<AssignedMerchandise> Merchandises { get; set; } = [];

        public bool HasAssignedCollaborators { get; set; } = false;
    }

    public class AssignedMerchandise
    {
        public Guid? WarehouseId { get; set; }
        public Guid? MerchandiseId { get; set; }
        public Guid? MerchandisePresentationId { get; set; }
        public string? MerchandiseDescription { get; set; }
        public DestinationType? DestinationType { get; set; }
        public decimal? MerchandiseQuantity { get; set; }
        public decimal? MerchandiseWeight { get; set; }
        public decimal? MerchandisePackageCount { get; set; }
        public UnloadingMerchandiseType? MerchandiseType { get; set; }

        public Guid? EquipmentId { get; set; }
        public bool HasOutsourcedCrew { get; set; } = false;
        public bool HasOutsourcedMachinery { get; set; } = false;
        public int? OutsourcedCrewCount { get; set; }
        public string? OutsourcedMachinerySupplier { get; set; }

        public List<AssignedCollaborator> AssignedCollaborators { get; set; } = [];
    }

    public class AssignedCollaborator
    {
        public Guid CollaboratorId { get; set; }
        public AssignmentCollaboratorsRoles Role { get; set; }
    }
}
