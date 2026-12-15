using FluentValidation;

using ERP.Core.Application.Commons.Bases;
using ERP.Core.Warehouse.Api.Application.Features.ProductPresentations.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.ProductPresentations.v1.Validators;

public class RegisterProductPresentationsValidator : BaseRequestValidator<RegisterProductPresentationsCommand>
{
    public RegisterProductPresentationsValidator()
    {
        RuleFor(x => x.MerchandiseId)
            .NotEmpty().WithMessage("La mercadería es requerida.");

        RuleFor(x => x.Presentations)
            .NotNull().WithMessage("Debe indicar al menos una presentación.")
            .Must(p => p is { Count: > 0 }).WithMessage("Debe indicar al menos una presentación.");

        RuleForEach(x => x.Presentations).ChildRules(item =>
        {
            item.RuleFor(x => x.Name)
                .NotEmpty().WithMessage("El nombre de la presentación es requerido.")
                .MaximumLength(100).WithMessage("El nombre de la presentación no puede superar los 100 caracteres.");
        });
    }
}
