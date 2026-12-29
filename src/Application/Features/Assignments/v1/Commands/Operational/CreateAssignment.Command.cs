using MediatR;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Dtos.Operational;

namespace ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Commands.Operational
{
    public class CreateAssignmentCommand : BaseRequest, IRequest<CreateAssignmentResponseDto>
    {
        public Guid OperationalOrderId { get; set; }
        public Guid CustomerId { get; set; }
        public string? Observations { get; set; }

        public List<CreateAssignmentMerchandiseCommand> Merchandises { get; set; } = [];
    }

    public class CreateAssignmentMerchandiseCommand
    {
        public Guid? MerchandiseId { get; set; }
        public Guid? MerchandisePresentationId { get; set; }
        public string? MerchandiseDescription { get; set; }
        public decimal? Quantity { get; set; }
        public decimal? Weight { get; set; }
        public decimal? PackageCount { get; set; }
        public UnloadingMerchandiseType? MerchandiseType { get; set; }
        public string? Observations { get; set; }

        public Guid? WarehouseId { get; set; }

        // Recursos propios (catálogo)
        public Guid? EquipmentId { get; set; }
        public List<CreateAssignmentCollaboratorCommand> Collaborators { get; set; } = [];

        // Recursos tercerizados (se persisten en AdditionalData de la mercadería)
        public bool HasOutsourcedCrew { get; set; }
        // null = no tocado (patch parcial); lista (incl. vacía) = valor explícito.
        public List<CreateAssignmentOutsourcedCrewCommand>? OutsourcedCrews { get; set; } = null;

        public bool HasOutsourcedMachinery { get; set; }
        public List<CreateAssignmentOutsourcedMachineryCommand>? OutsourcedMachineries { get; set; } = null;
    }

    public class CreateAssignmentCollaboratorCommand
    {
        public Guid CollaboratorId { get; set; }
        public AssignmentCollaboratorsRoles Role { get; set; }

        // PATCH support (ignorados en POST)
        public Guid? AssignmentCollaboratorId { get; set; }
        public bool IsDeleted { get; set; } = false;
    }

    public class CreateAssignmentOutsourcedCrewCommand
    {
        public string? Name { get; set; }
        public string? IdentificationNumber { get; set; }
    }

    public class CreateAssignmentOutsourcedMachineryCommand
    {
        public EquipmentType? Type { get; set; }
        public string? Supplier { get; set; }
        public string? Chasis { get; set; }
    }
}
