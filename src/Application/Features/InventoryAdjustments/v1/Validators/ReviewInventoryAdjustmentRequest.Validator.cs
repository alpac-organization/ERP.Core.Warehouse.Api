using FluentValidation;
using ERP.Core.Application.Commons.Bases;
using ERP.Core.Warehouse.Api.Application.Features.InventoryAdjustments.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.InventoryAdjustments.v1.Validators
{
    public class ReviewInventoryAdjustmentRequestValidator : BaseRequestValidator<ReviewInventoryAdjustmentRequestCommand>
    {
        public ReviewInventoryAdjustmentRequestValidator()
        {
            RuleFor(x => x.AdjustmentRequestId)
                .NotEmpty()
                .WithMessage("El identificador de la solicitud de ajuste es obligatorio.");

            RuleFor(x => x.ReviewComments)
                .MaximumLength(1000)
                .WithMessage("Los comentarios de revisión no pueden exceder los 1000 caracteres.")
                .When(x => !string.IsNullOrWhiteSpace(x.ReviewComments));

            When(x => !x.Approve, () =>
            {
                RuleFor(x => x.ReviewComments)
                    .NotEmpty()
                    .WithMessage("Debe ingresar un comentario al rechazar la solicitud de ajuste.");
            });

            When(x => x.Approve && x.ApplyPayrollDeduction == true, () =>
            {
                RuleFor(x => x.NumberFortnights)
                    .GreaterThanOrEqualTo(1)
                    .LessThanOrEqualTo(48)
                    .WithMessage("El número de quincenas debe estar entre 1 y 48.")
                    .When(x => x.NumberFortnights.HasValue);

                RuleFor(x => x.DeductionAmount)
                    .GreaterThan(0m)
                    .WithMessage("El monto de la deducción debe ser mayor a cero.")
                    .When(x => x.DeductionAmount.HasValue);
            });
        }
    }
}
