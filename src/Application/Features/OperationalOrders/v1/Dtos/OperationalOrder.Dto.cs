using ERP.Core.Database.Domain.Enums;

namespace ERP.Core.Warehouse.Api.Application.Features.OperationalOrders.v1.Dtos
{
    public class OperationalOrderDto
    {
        public Guid OperationOrderId { get; set; }
        public string? ReceptionCode { get; set; }
        public string? PoCode { get; set; }
        public string? DocumentNumber { get; set; }
        public DocumentType DocumentType { get; set; }
        public OperationalOrderStatus Status { get; set; }
        public bool IsAlerted { get; set; }
        public bool IsConsolidated { get; set; }

        /// <summary>
        /// Cantidad de consignatarios/clientes asociados a la DUCA (sin duplicar la DUCA).
        /// </summary>
        public int ConsigneesCount { get; set; }

        /// <summary>
        /// Modalidad operativa de atención (por cliente o por agencia).
        /// </summary>
        public DucaBillingMode? BillingMode { get; set; }
    }
}