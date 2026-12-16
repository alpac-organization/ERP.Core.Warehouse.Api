using FluentValidation;
using ERP.Core.Application.Commons.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Validators;

public class RegisterMerchandiseValidator : BaseRequestValidator<RegisterMerchandiseCommand>
{
    public RegisterMerchandiseValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("El nombre es requerido.").MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(500).When(x => x.Description != null);
    }
}
