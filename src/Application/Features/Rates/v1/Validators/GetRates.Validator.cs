using FluentValidation;

using ERP.Core.Application.Commons.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Rates.v1.Queries;

namespace ERP.Core.Warehouse.Api.Application.Features.Rates.v1.Validators;

public class GetRatesValidator : BaseRequestValidator<GetRatesQuery>
{
    public GetRatesValidator()
    {
        When(x => x.RateType.HasValue, () =>
        {
            RuleFor(x => x.RateType!.Value)
                .IsInEnum().WithMessage("El tipo de tarifa no es válido.");
        });

        RuleFor(x => x.Search)
            .MaximumLength(100).WithMessage("El criterio de búsqueda no puede superar los 100 caracteres.");
    }
}
