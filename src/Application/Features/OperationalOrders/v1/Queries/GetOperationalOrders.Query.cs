using MediatR;
using ERP.Core.Domain.Entities.Bases;
using ERP.Core.Database.Domain.Enums;

using ERP.Core.Warehouse.Api.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.OperationalOrders.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.OperationalOrders.v1.Queries
{
    public class GetOperationalOrdersQuery : BaseRequest, IRequest<PagedResponse<OperationalOrderDto>>
    {
        public string? PoCode { get; set; }
        public string? CustomerCif { get; set; }

        /// <summary>
        /// Filtra por consignatario/cliente de la DUCA (colección), sin duplicar filas de la orden.
        /// </summary>
        public Guid? CustomerId { get; set; }

        /// <summary>
        /// Agencia que trajo la carga.
        /// </summary>
        public Guid? AgencyId { get; set; }

        /// <summary>
        /// Modalidad operativa de atención (por cliente o por agencia).
        /// </summary>
        public DucaBillingMode? BillingMode { get; set; }

        public DocumentType? DocumentType { get; set; }
        public OperationalOrderStatus? Status { get; set; }

        /// <summary>
        /// Filtrar por órdenes que tienen al menos un consignatario.
        /// </summary>
        public bool? HasConsignees { get; set; }

        public int PageSize { get; set; }
        public int PageNumber { get; set; }
    }
}