using FluentValidation;
using ERP.Core.Application.Commons.Bases;
using ERP.Core.Warehouse.Api.Application.Features.ServicesCategories.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.ServicesCategories.v1.Validators;

public class RegisterServicesCategoryValidator : BaseRequestValidator<RegisterServicesCategoryCommand>
{
    public RegisterServicesCategoryValidator()
    {
        RuleFor(c => c.ServiceType)
            .IsInEnum().WithMessage("El tipo de servicio no es válido.");

        RuleFor(c => c.Code)
            .NotEmpty().WithMessage("El código de la categoría es requerido.")
            .MaximumLength(50).WithMessage("El código de la categoría no puede superar los 50 caracteres.");

        RuleFor(c => c.Name)
            .NotEmpty().WithMessage("El nombre de la categoría es requerido.")
            .MaximumLength(150).WithMessage("El nombre de la categoría no puede superar los 150 caracteres.");

        RuleFor(c => c.Description)
            .MaximumLength(500).WithMessage("La descripción no puede superar los 500 caracteres.");
    }
}
