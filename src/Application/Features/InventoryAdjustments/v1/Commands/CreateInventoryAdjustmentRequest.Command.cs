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
        public InventoryAdjustmentDeductibleType? DeductibleType { get; set; }
        public string Justification { get; set; } = string.Empty;

        /// <summary>
        /// Obligatorio cuando Reason es Damage o HandlingDispatch y DeductibleType == Collaborator.
        /// </summary>
        public Guid? CollaboratorId { get; set; }

        /// <summary>
        /// Justificación del cargo al colaborador (obligatorio cuando DeductibleType == Collaborator).
        /// </summary>
        public string? ChargeJustification { get; set; }
    }
}
