using ERP.Core.Application.Commons.Bases;
using ERP.Core.Warehouse.Api.Application.Features.ServicesCategories.v1.Queries;
using FluentValidation;

namespace ERP.Core.Warehouse.Api.Application.Features.ServicesCategories.v1.Validators;

public class GetServicesCategoriesValidator : BaseRequestValidator<GetServicesCategoriesQuery>
{
    public GetServicesCategoriesValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThan(0).WithMessage("El número de página debe ser mayor a 0.");

        RuleFor(x => x.PageSize)
            .GreaterThan(0).WithMessage("El tamaño de página debe ser mayor a 0.")
            .LessThanOrEqualTo(100).WithMessage("El tamaño de página no puede superar 100.");

        When(x => x.ServiceType.HasValue, () =>
        {
            RuleFor(x => x.ServiceType!.Value)
                .IsInEnum().WithMessage("El tipo de servicio no es válido.");
        });
    }
}
