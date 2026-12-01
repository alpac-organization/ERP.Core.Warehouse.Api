using ERP.Core.Application.Commons.Bases;
using ERP.Core.Warehouse.Api.Application.Features.ChargeItems.v1.Queries;
using FluentValidation;

namespace ERP.Core.Warehouse.Api.Application.Features.ChargeItems.v1.Validators;

public class GetChargeItemsValidator : BaseRequestValidator<GetChargeItemsQuery>
{
    public GetChargeItemsValidator()
    {
        RuleFor(x => x.ServicesCategoryId)
            .NotEmpty().WithMessage("El identificador de la categoría es requerido.");

        RuleFor(x => x.PageNumber)
            .GreaterThan(0).WithMessage("El número de página debe ser mayor a 0.");

        RuleFor(x => x.PageSize)
            .GreaterThan(0).WithMessage("El tamaño de página debe ser mayor a 0.")
            .LessThanOrEqualTo(100).WithMessage("El tamaño de página no puede superar 100.");
    }
}
