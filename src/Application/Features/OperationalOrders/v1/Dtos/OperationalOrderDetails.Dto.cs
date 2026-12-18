using ERP.Core.Database.Domain.Entities.Bases;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.ReceptionEntrance.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.OperationalOrders.v1.Dtos
{
    public class OperationalOrderDetailsDto : OperationalOrderDto
    {
        public string? ShippingCompany { get; set; }
        public string? Sender { get; set; }
        public decimal? TotalWeight { get; set; }
        public decimal? TotalPackagesCount { get; set; }
        public string? Description { get; set; }
        public bool? IsInTransit { get; set; }

        /// <summary>
        /// Agencia que trajo la carga (operativo).
        /// </summary>
        public Guid? AgencyId { get; set; }
        public string? AgencyName { get; set; }

        /// <summary>
        /// Consignatarios/clientes de la DUCA. Por cada consignatario se incluye
        /// su información de cliente y la colección de mercaderías asociadas.
        /// </summary>
        public List<ConsigneeDetailDto> Consignees { get; set; } = [];

        //Información de recepción de alpac.
        public CostCenterInformation? CostCenterInformation { get; set; }
        public ReceptionEntranceDetailsDto? ReceptionEntranceInformation { get; set; }

        /// <summary>
        /// Documentos hermanos que comparten la misma recepción (solo si IsConsolidated).
        /// </summary>
        public List<ConsolidatedSiblingDto> ConsolidatedGroup { get; set; } = [];
    }

    public class ConsolidatedSiblingDto
    {
        public Guid OperationOrderId { get; set; }
        public string? DocumentNumber { get; set; }
        public OperationalOrderStatus Status { get; set; }
        public bool IsAlerted { get; set; }
    }

    public class ConsigneeDetailDto
    {
        public Guid OperationalOrderConsigneeId { get; set; }
        public Guid CustomerId { get; set; }
        public string? CustomerName { get; set; }
        public string? CustomerCif { get; set; }

        /// <summary>
        /// Información completa del cliente consignatario.
        /// </summary>
        public CustomerDto? Customer { get; set; }

        /// <summary>
        /// Mercaderías de este consignatario (solo los datos que se llenan en el command por mercadería).
        /// </summary>
        public List<MerchandiseDetailDto> Merchandises { get; set; } = [];
    }

    public class MerchandiseDetailDto
    {
        public Guid? MerchandiseId { get; set; }
        public string? MerchandiseName { get; set; }
        public Guid? MerchandisePresentationId { get; set; }
        public string? MerchandisePresentationName { get; set; }
        public string? MerchandiseDescription { get; set; }
        public decimal? Quantity { get; set; }
        public decimal? Weight { get; set; }
        public decimal? PackageCount { get; set; }
    }
}
