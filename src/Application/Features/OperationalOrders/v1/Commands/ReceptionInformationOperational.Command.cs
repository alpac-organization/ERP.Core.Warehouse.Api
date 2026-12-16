using MediatR;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Domain.Entities.Bases;

namespace ERP.Core.Warehouse.Api.Application.Features.OperationalOrders.v1.Commands
{
    public class ReceptionInformationOperationalCommand : BaseRequest, IRequest<Unit>
    {
        public Guid OperationalOrderId { get; set; }

        /// Agencia que trajo la carga. Solo relevante cuando BillingMode = PerClient.
        public Guid? AgencyId { get; set; }

        /// Modalidad operativa de atención: por cliente o por agencia.
        public DucaBillingMode? BillingMode { get; set; }

        /// Consignatarios/clientes de la DUCA. Permite varios clientes sin duplicar la DUCA ni el ingreso.
        /// En modo ByAgency, uno de ellos debe ser un cliente con IsAgency = true (facturable).
        public List<ConsigneeCreate>? Consignees { get; set; }

        /// CustomerId de consignatarios a eliminar de esta DUCA.
        /// La baja es lógica y en cascada: también se dan de baja sus asignaciones activas.
        public List<Guid>? RemoveConsignees { get; set; }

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
        public Guid CustomerId { get; set; }
    }

    public class MerchandiseCreate
    {
        public Guid? MerchandiseId { get; set; }
        public Guid? MerchandisePresentationId { get; set; }
        public string? MerchandiseDescription { get; set; }

        /// Cantidad del producto de esta línea (mercadería del consignatario).
        public decimal? Quantity { get; set; }

        /// Peso de esta línea (contribuye al TotalWeight de la DUCA).
        public decimal? Weight { get; set; }

        /// Bultos de esta línea (contribuyen al TotalPackagesCount de la DUCA).
        public decimal? PackageCount { get; set; }

        /// Cliente consignatario dueño de esta mercancía dentro de la DUCA.
        /// Se usa cuando la DUCA tiene varios consignatarios para no duplicar la DUCA/ingreso.
        public Guid? ConsigneeCustomerId { get; set; }
    }
}