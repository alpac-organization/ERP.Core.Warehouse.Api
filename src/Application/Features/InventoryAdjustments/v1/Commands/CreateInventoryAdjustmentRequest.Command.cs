using System.Text.Json.Serialization;
using MediatR;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.InventoryAdjustments.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.InventoryAdjustments.v1.Commands
{
    public class CreateInventoryAdjustmentRequestCommand : BaseRequest, IRequest<CreateInventoryAdjustmentRequestResponse>
    {
        [JsonIgnore]
        public Guid PhysicalCountId { get; set; }

        [JsonIgnore]
        public Guid PhysicalCountLineId { get; set; }

        public InventoryAdjustmentReason Reason { get; set; }
        public string Justification { get; set; } = string.Empty;

        /// <summary>
        /// Obligatorio cuando Reason == Damage.
        /// </summary>
        public Guid? CollaboratorId { get; set; }

        /// <summary>
        /// Justificación del cargo al colaborador (obligatorio cuando Reason == Damage).
        /// </summary>
        public string? ChargeJustification { get; set; }
    }
}
