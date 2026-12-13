using MediatR;
using ERP.Core.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Domain.Enums;

namespace ERP.Core.Warehouse.Api.Application.Features.PurchaseOrders.v1.Queries
{
    public class GetPurchaseOrderDocumentQuery : BaseRequest, IRequest<object>
    {
        public Guid PurchaseOrderId { get; set; }

        public PurchaseOrderDocumentType DocumentType { get; set; } = PurchaseOrderDocumentType.PurchaseOrder;
    }
}
