using MediatR;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Domain.Entities.Bases;

namespace ERP.Core.Warehouse.Api.Application.Features.OperationalOrders.v1.Commands
{
    public class ReceptionInformationOperationalCommand : BaseRequest, IRequest<Unit>
    {
        public Guid OperationalOrderId { get; set; }

        //Información de recepción...
        /// <summary>
        /// Agencia que trajo la carga. Solo relevante cuando BillingMode = PerClient.
        /// </summary>
        public Guid? AgencyId { get; set; }

        /// <summary>
        /// Modalidad operativa de atención: por cliente o por agencia.
        /// </summary>
        public DucaBillingMode? BillingMode { get; set; }

        /// <summary>
        /// Consignatarios/clientes de la DUCA. Permite varios clientes sin duplicar la DUCA ni el ingreso.
        /// En modo ByAgency, uno de ellos debe ser un cliente con IsAgency = true (facturable).
        /// </summary>
        public List<ConsigneeCreate>? Consignees { get; set; }

        public string? Description { get; set; }
        public string? DocumentNumber { get; set; }
        public decimal? PackageAmount { get; set; }
        public decimal? MerchandiseWeight { get; set; }
        public string? ShippingCompany { get; set; }
        public string? Sender { get; set; }
        public bool? IsAlerted { get; set; }
        public bool? HasConsignees { get; set; }
        public bool? IsInTransit { get; set; }


        public List<MerchandiseCreate>? Merchandises { get; set; }
    }

    public class ConsigneeCreate
    {
        /// <summary>
        /// Cliente propio de la empresa dueño de la mercancía/línea dentro de la DUCA.
        /// </summary>
        public Guid CustomerId { get; set; }
    }

    public class MerchandiseCreate
    {
        public string? Merchandise { get; set; }
        public string? MerchandiseDescription { get; set; }

        /// <summary>
        /// Cantidad del producto de esta línea (mercadería del consignatario).
        /// </summary>
        public decimal? Quantity { get; set; }

        /// <summary>
        /// Peso de esta línea (contribuye al TotalWeight de la DUCA).
        /// </summary>
        public decimal? Weight { get; set; }

        /// <summary>
        /// Bultos de esta línea (contribuyen al TotalPackagesCount de la DUCA).
        /// </summary>
        public decimal? PackageCount { get; set; }

        /// <summary>
        /// Cliente consignatario dueño de esta mercancía dentro de la DUCA.
        /// Se usa cuando la DUCA tiene varios consignatarios para no duplicar la DUCA/ingreso.
        /// </summary>
        public Guid? ConsigneeCustomerId { get; set; }
    }
}