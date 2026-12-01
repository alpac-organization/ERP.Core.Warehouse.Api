using FluentValidation;
using ERP.Core.Application.Commons.Bases;
using ERP.Core.Warehouse.Api.Application.Features.ChargeItems.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.ChargeItems.v1.Validators;

public class RegisterChargeItemValidator : BaseRequestValidator<RegisterChargeItemCommand>
{
    public RegisterChargeItemValidator()
    {
        RuleFor(c => c.ServicesCategoryId)
            .NotEmpty().WithMessage("El identificador de la categoría es requerido.");

        RuleFor(c => c.Code)
            .NotEmpty().WithMessage("El código del rubro es requerido.")
            .MaximumLength(15).WithMessage("El código del rubro no puede superar los 15 caracteres.");

        RuleFor(c => c.Name)
            .NotEmpty().WithMessage("El nombre del rubro es requerido.")
            .MaximumLength(150).WithMessage("El nombre del rubro no puede superar los 150 caracteres.");

        RuleFor(c => c.Description)
            .MaximumLength(500).WithMessage("La descripción no puede superar los 500 caracteres.");
    }
}
