using System.Text.Json.Serialization;
using MediatR;
using ERP.Core.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.InventoryAdjustments.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.InventoryAdjustments.v1.Commands
{
    public class ReviewInventoryAdjustmentRequestCommand : BaseRequest, IRequest<ReviewInventoryAdjustmentRequestResponse>
    {
        [JsonIgnore]
        public Guid AdjustmentRequestId { get; set; }

        public bool Approve { get; set; }
        public string? ReviewComments { get; set; }

        /// <summary>
        /// Solo aplica al aprobar solicitudes con motivo Damage.
        /// </summary>
        public bool? ApplyPayrollDeduction { get; set; }

        /// <summary>
        /// Cantidad de quincenas para aplicar la deducción a nómina (por defecto 1).
        /// </summary>
        public int? NumberFortnights { get; set; }

        /// <summary>
        /// Monto a deducir en C$ (si se omite, se usa el costo total calculado de la solicitud).
        /// </summary>
        public decimal? DeductionAmount { get; set; }
    }
}
