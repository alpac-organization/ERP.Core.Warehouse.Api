using FluentValidation;

using ERP.Core.Application.Commons.Bases;
using ERP.Core.Warehouse.Api.Application.Features.ProductPresentations.v1.Queries;

namespace ERP.Core.Warehouse.Api.Application.Features.ProductPresentations.v1.Validators;

public class GetProductPresentationsValidator : BaseRequestValidator<GetProductPresentationsQuery>
{
    public GetProductPresentationsValidator()
    {
        RuleFor(x => x.Search)
            .MaximumLength(100).WithMessage("El criterio de búsqueda no puede superar los 100 caracteres.");
    }
}
