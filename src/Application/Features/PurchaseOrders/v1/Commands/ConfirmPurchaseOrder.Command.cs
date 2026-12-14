using System.Text.Json.Serialization;
using MediatR;

using ERP.Core.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.PurchaseOrders.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.PurchaseOrders.v1.Commands
{
    public class ConfirmPurchaseOrderCommand : BaseRequest, IRequest<ConfirmPurchaseOrderResultDto>
    {
        [JsonIgnore]
        public Guid PurchaseOrderId { get; set; }

        public List<ConfirmPurchaseOrderItemDto> Items { get; set; } = [];
    }

    public class ConfirmPurchaseOrderItemDto
    {
        public Guid PurchaseOrderItemId { get; set; }
        public decimal Quantity { get; set; }
    }
}
