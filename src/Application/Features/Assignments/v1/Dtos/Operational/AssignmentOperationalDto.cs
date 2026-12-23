using ERP.Core.Database.Domain.Enums;

namespace ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Dtos.Operational
{
    public class AssignmentOperationalDto
    {
        public Guid AssignmentId { get; set; }
        public Guid OperationalOrderId { get; set; }

        public string? ReceptionCode { get; set; }
        public string? PoCode { get; set; }

        public string? DocumentNumber { get; set; }
        public DocumentType? DocumentType { get; set; }

        public Guid? CustomerId { get; set; }
        public string? CustomerName { get; set; }

        public AssignmentOperationalStatus Status { get; set; }

        public bool IsAlerted { get; set; }

        public int TotalMerchandiseCount { get; set; }
        public int MerchandiseWithWarehouseCount { get; set; }
        public int MerchandiseWithCollaboratorsCount { get; set; }
        public int MerchandiseWithEquipmentCount { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}