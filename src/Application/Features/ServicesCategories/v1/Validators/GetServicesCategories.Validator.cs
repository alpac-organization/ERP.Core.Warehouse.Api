using ERP.Core.Application.Commons.Bases;
using ERP.Core.Warehouse.Api.Application.Features.ServicesCategories.v1.Queries;
using FluentValidation;

namespace ERP.Core.Warehouse.Api.Application.Features.ServicesCategories.v1.Validators;

public class GetServicesCategoriesValidator : BaseRequestValidator<GetServicesCategoriesQuery>
{
    public GetServicesCategoriesValidator()
    {
        When(x => x.ServiceType.HasValue, () =>
        {
            RuleFor(x => x.ServiceType!.Value)
                .IsInEnum().WithMessage("El tipo de servicio no es válido.");
        });
    }
}
