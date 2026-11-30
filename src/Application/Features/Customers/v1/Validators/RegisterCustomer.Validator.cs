using FluentValidation;
using ERP.Core.Application.Commons.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Validators;

public class RegisterCustomerValidator : BaseRequestValidator<RegisterCustomerCommand>
{
    public RegisterCustomerValidator()
    {
        RuleFor(c => c.LegalName)
            .NotEmpty().WithMessage("El nombre del Cliente es requerido.")
            .MaximumLength(200).WithMessage("El nombre de cliente no puede superar los 200 caracteres.");

        RuleFor(c => c.IdentificationNumber)
            .MaximumLength(20).WithMessage("El número de identificación no puede superar los 20 caracteres.");

        RuleFor(c => c.CustomerType)
            .IsInEnum().WithMessage("El tipo de cliente no es válido.");

        RuleFor(c => c.IdentificationType)
            .IsInEnum().WithMessage("El tipo de identificación no es válido.");

        RuleFor(c => c.CreditDays)
            .GreaterThanOrEqualTo(0).WithMessage("Los días de crédito no pueden ser negativos.");

        RuleFor(c => c.GraceDays)
            .GreaterThanOrEqualTo(0).WithMessage("Los días de gracia no pueden ser negativos.");

        RuleFor(c => c.Phone)
            .MaximumLength(50).WithMessage("El teléfono no puede superar los 50 caracteres.");

        RuleFor(c => c.Address)
            .MaximumLength(300).WithMessage("La dirección no puede superar los 300 caracteres.");
    }
}