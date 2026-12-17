using MediatR;
using ERP.Core.Domain.Entities.Bases;
using ERP.Core.Database.Domain.Enums;

using ERP.Core.Warehouse.Api.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.OperationalOrders.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.OperationalOrders.v1.Queries
{
    public class GetOperationalOrdersQuery : BaseRequest, IRequest<OperationalOrderListResponseDto>
    {
        public string? PoCode { get; set; }
        public string? CustomerCif { get; set; }
        public string? DocumentNumber { get; set; }
        public string? ReceptionCode { get; set; }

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
        public bool? IsAlerted { get; set; }

        public int PageSize { get; set; }
        public int PageNumber { get; set; }
    }
}