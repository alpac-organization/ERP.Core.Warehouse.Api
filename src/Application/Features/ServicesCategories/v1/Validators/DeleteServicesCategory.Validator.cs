using ERP.Core.Application.Commons.Bases;
using ERP.Core.Warehouse.Api.Application.Features.ServicesCategories.v1.Commands;
using FluentValidation;

namespace ERP.Core.Warehouse.Api.Application.Features.ServicesCategories.v1.Validators;

public class DeleteServicesCategoryValidator : BaseRequestValidator<DeleteServicesCategoryCommand>
{
    public DeleteServicesCategoryValidator()
    {
        RuleFor(x => x.ServicesCategoryId)
            .NotEmpty().WithMessage("El identificador de la categoría es requerido.");
    }
}
