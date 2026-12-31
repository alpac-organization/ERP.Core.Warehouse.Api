using ERP.Core.Database.Domain.Enums;

namespace ERP.Core.Warehouse.Api.Application.Features.OperationalOrders.v1.Dtos
{
    public class AvailableAssignmentOperationalOrderDto
    {
        public Guid OperationOrderId { get; set; }
        public string? ReceptionCode { get; set; }
        public string? PoCode { get; set; }
        public string? DocumentNumber { get; set; }
        public DocumentType DocumentType { get; set; }
        public OperationalOrderStatus Status { get; set; }
        public bool IsConsolidated { get; set; }

        /// <summary>
        /// Solo consignatarios/clientes de la orden que aún no tienen una asignación activa.
        /// </summary>
        public List<AvailableAssignmentConsigneeDto> Consignees { get; set; } = [];
    }

    public class AvailableAssignmentConsigneeDto
    {
        public Guid OperationalOrderConsigneeId { get; set; }
        public Guid CustomerId { get; set; }
        public string? CustomerName { get; set; }
        public string? CustomerCif { get; set; }
    }
}
