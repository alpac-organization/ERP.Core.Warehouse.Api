using FluentValidation;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Application.Commons.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Rates.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.Rates.v1.Validators;

public class RegisterRatesValidator : BaseRequestValidator<RegisterRatesCommand>
{
    public RegisterRatesValidator()
    {
        RuleFor(x => x.Rates)
            .NotNull().WithMessage("La lista de tarifas es requerida.");

        RuleFor(x => x)
            .Must(x => x.ApplyAllGeneral || x.Rates is { Count: > 0 })
            .WithMessage("Debe indicar al menos una tarifa o activar apply_all_general.");

        RuleFor(x => x)
            .Must(x => !x.ApplyAllGeneral || x.CustomerId.HasValue)
            .WithMessage("apply_all_general solo aplica a tarifas de cliente.");

        RuleForEach(x => x.Rates).ChildRules(item =>
        {
            item.When(x => !x.SourceRateId.HasValue, () =>
            {
                item.RuleFor(x => x.ServicesCategoryId)
                    .NotEmpty().WithMessage("El identificador de la categoría es requerido.");

                item.RuleFor(x => x.ChargeItemId)
                    .NotEmpty().WithMessage("El identificador del rubro es requerido.");

                item.RuleFor(x => x.RateType)
                    .IsInEnum().WithMessage("El tipo de tarifa no es válido.")
                    .NotEqual(RateType.None).WithMessage("El tipo de tarifa no puede ser None.");

                item.RuleFor(x => x.ValorType)
                    .IsInEnum().WithMessage("El tipo de valor no es válido.")
                    .NotEqual(ValorRateType.None).WithMessage("El tipo de valor no puede ser None.");
            });

            item.When(x => x.BillingPeriod.HasValue, () =>
            {
                item.RuleFor(x => x.BillingPeriod!.Value)
                    .IsInEnum().WithMessage("El período de facturación no es válido.");
            });

            item.When(x => x.ValidTo.HasValue, () =>
            {
                item.RuleFor(x => x.ValidTo!.Value)
                    .GreaterThanOrEqualTo(DateTime.UtcNow.Date)
                    .WithMessage("La fecha fin debe ser mayor o igual a la fecha de inicio.");
            });
        });
    }
}
