using FluentValidation;
using ERP.Core.Warehouse.Api.Application.Features.PurchaseOrders.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.PurchaseOrders.v1.Validators
{
    public class ConfirmPurchaseOrderValidator : AbstractValidator<ConfirmPurchaseOrderCommand>
    {
        public ConfirmPurchaseOrderValidator()
        {
            RuleFor(x => x.PurchaseOrderId)
                .NotEmpty().WithMessage("El identificador de la orden de compra es obligatorio.");

            RuleFor(x => x.Items)
                .NotEmpty().WithMessage("Debe especificar al menos un producto para procesar la orden de compra.");

            RuleFor(x => x.Items)
                .Must(items => items.Any(item => item.Quantity > 0))
                .When(x => x.Items is { Count: > 0 })
                .WithMessage("Debe procesar al menos un producto con cantidad mayor a cero.");

            RuleForEach(x => x.Items).ChildRules(item =>
            {
                item.RuleFor(i => i.PurchaseOrderItemId)
                    .NotEmpty().WithMessage("El identificador del ítem de la orden es obligatorio.");

                item.RuleFor(i => i.Quantity)
                    .GreaterThanOrEqualTo(0m).WithMessage("La cantidad a procesar no puede ser negativa.")
                    .PrecisionScale(18, 2, true).WithMessage("La cantidad admite máximo 2 decimales.");
            });
        }
    }
}
