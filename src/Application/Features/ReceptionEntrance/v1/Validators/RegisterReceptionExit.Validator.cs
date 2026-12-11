using FluentValidation;
using ERP.Core.Warehouse.Api.Application.Features.ReceptionEntrance.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.ReceptionEntrance.v1.Validators;

public class RegisterReceptionExitValidator : AbstractValidator<RegisterReceptionExitCommand>
{
    private static readonly string[] AllowedTargets = ["Vehicle", "Container", "Both"];

    public RegisterReceptionExitValidator()
    {
        When(x => !string.IsNullOrWhiteSpace(x.ExitTarget), () =>
        {
            RuleFor(x => x.ExitTarget)
                .Must(t => AllowedTargets.Contains(t, StringComparer.OrdinalIgnoreCase))
                .WithMessage("El objetivo de salida debe ser 'Vehicle', 'Container' o 'Both'.");
        });
    }
}
