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

        // representa pertenencia a grupo de la misma recepcion
        public bool IsConsolidated { get; set; }

        /// Cantidad de consignatarios/clientes asociados a la DUCA (sin duplicar la DUCA).
        public int ConsigneesCount { get; set; }

        /// Modalidad operativa de atención (por cliente o por agencia).
        public DucaBillingMode? BillingMode { get; set; }

        public class Stats
        {
            public int PendingDocuments { get; set; }
        }
    }
}