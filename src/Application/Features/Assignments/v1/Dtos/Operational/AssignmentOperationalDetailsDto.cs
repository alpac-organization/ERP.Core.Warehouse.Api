using ERP.Core.Database.Domain.Enums;
using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Dtos.Warehouse;

namespace ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Dtos.Operational
{
    public class AssignmentOperationalDetailsDto : AssignmentOperationalDto
    {
        public string? Observations { get; set; }
        public string? AdditionalDataAssignmentOperational { get; set; }

        public AssignmentConsigneeDto? Consignee { get; set; }
        public List<AssignmentMerchandiseDetailsDto> Merchandises { get; set; } = [];
        public List<ReceptionAssignmentShortcutDto> OtherReceptionAssignments { get; set; } = [];
    }

    public class ReceptionAssignmentShortcutDto
    {
        public Guid AssignmentId { get; set; }
        public Guid OperationalOrderId { get; set; }
        public string? ReceptionCode { get; set; }
        public string? PoCode { get; set; }
        public string? CustomerName { get; set; }
        public AssignmentOperationalStatus Status { get; set; }
    }

    public class AssignmentConsigneeDto
    {
        public Guid OperationalOrderConsigneeId { get; set; }
        public Guid? CustomerId { get; set; }
        public string? CustomerLegalName { get; set; }
        public string? CustomerTradeName { get; set; }
        public string? CustomerCode { get; set; }
        public CustomerType? CustomerType { get; set; }

    }

    public class AssignmentMerchandiseDetailsDto
    {
        public Guid AssignmentMerchandiseId { get; set; }
        public AssignmentOperationalStatus Status { get; set; }

        public Guid? MerchandiseId { get; set; }
        public string? MerchandiseName { get; set; }
        public MerchandiseCategory? Category { get; set; }
        public Guid? MerchandisePresentationId { get; set; }
        public string? MerchandisePresentationName { get; set; }
        public string? MerchandiseDescription { get; set; }

        public decimal? Quantity { get; set; }
        public decimal? Weight { get; set; }
        public decimal? PackageCount { get; set; }
        public UnloadingMerchandiseType? MerchandiseType { get; set; }
        public string? Observations { get; set; }

        public bool HasOutsourcedCrew { get; set; }
        public bool HasOutsourcedMachinery { get; set; }

        public WarehouseInformation? Warehouse { get; set; }
        public AssignmentEquipmentDto? Equipment { get; set; }
        public List<AssignmentCollaboratorDto> Collaborators { get; set; } = [];
        public List<AssignmentStockPlacementsInformation> StockPlacements { get; set; } = [];
        public List<AssignmentCodeDto> Codes { get; set; } = [];
        public string? AdditionalDataAssignmentMerchandise { get; set; }
    }

    public class AssignmentEquipmentDto
    {
        public Guid EquipmentId { get; set; }
        public Guid EquipmentTypeId { get; set; }
        public string? EquipmentTypeCode { get; set; }
        public string? EquipmentTypeName { get; set; }
        public string? Code { get; set; }
        public string? Brand { get; set; }
        public string? Model { get; set; }
        public string? SerialNumber { get; set; }
        public string? LicensePlate { get; set; }
        public short Year { get; set; }
        public decimal? TankCapacityLiters { get; set; }
        public EquipmentStatus Status { get; set; }
        public List<FuelType> FuelTypes { get; set; } = [];
    }

    public class AssignmentCollaboratorDto
    {
        public Guid AssignmentCollaboratorId { get; set; }
        public Guid CollaboratorId { get; set; }
        public string? CollaboratorCode { get; set; }
        public string? FullName { get; set; }
        public string? IdentificationNumber { get; set; }
        public AssignmentCollaboratorsRoles Role { get; set; }
    }

    public class AssignmentCodeDto
    {
        public Guid CodeId { get; set; }
        public CodesType CodeType { get; set; }
        public string ImageUrl { get; set; } = string.Empty;
        public string CodeGenerated { get; set; } = string.Empty;
    }

    public class WarehouseInformation
    {
        public Guid WarehouseId { get; set; }
        public string Code { get; set; } = string.Empty;
        public WarehouseType WarehouseType { get; set; }
    }
}