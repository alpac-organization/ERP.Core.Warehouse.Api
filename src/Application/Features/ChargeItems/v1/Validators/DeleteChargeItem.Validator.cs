using ERP.Core.Application.Commons.Bases;
using ERP.Core.Warehouse.Api.Application.Features.ChargeItems.v1.Commands;
using FluentValidation;

namespace ERP.Core.Warehouse.Api.Application.Features.ChargeItems.v1.Validators;

public class DeleteChargeItemValidator : BaseRequestValidator<DeleteChargeItemCommand>
{
    public DeleteChargeItemValidator()
    {
        RuleFor(x => x.ServicesCategoryId)
            .NotEmpty().WithMessage("El identificador de la categoría es requerido.");

        RuleFor(x => x.ChargeItemId)
            .NotEmpty().WithMessage("El identificador del rubro es requerido.");
    }
}
