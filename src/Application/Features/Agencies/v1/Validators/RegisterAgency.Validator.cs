using ERP.Core.Application.Commons.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Agencies.v1.Commands;
using FluentValidation;

namespace ERP.Core.Warehouse.Api.Application.Features.Agencies.v1.Validators;

public class RegisterAgencyValidator : BaseRequestValidator<RegisterAgencyCommand>
{
    public RegisterAgencyValidator()
    {
        RuleFor(c => c.Name)
            .NotEmpty().WithMessage("El nombre de la agencia es requerido.")
            .MaximumLength(200).WithMessage("El nombre de la agencia no puede superar los 200 caracteres.");
    }
}
