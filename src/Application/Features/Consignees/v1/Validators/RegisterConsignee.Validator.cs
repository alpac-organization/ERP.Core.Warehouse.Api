using ERP.Core.Application.Commons.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Consignees.v1.Commands;
using FluentValidation;

namespace ERP.Core.Warehouse.Api.Application.Features.Consignees.v1.Validators;

public class RegisterConsigneeValidator : BaseRequestValidator<RegisterConsigneeCommand>
{
    public RegisterConsigneeValidator()
    {
        RuleFor(c => c.Name)
            .NotEmpty().WithMessage("El nombre del consignatario es requerido.")
            .MaximumLength(200).WithMessage("El nombre del consignatario no puede superar los 200 caracteres.");
    }
}
