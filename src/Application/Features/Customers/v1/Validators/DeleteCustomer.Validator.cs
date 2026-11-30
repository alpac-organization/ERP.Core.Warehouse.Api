using ERP.Core.Application.Commons.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Commands;
using FluentValidation;

namespace ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Validators;

public class DeleteCustomerValidator : BaseRequestValidator<DeleteCustomerCommand>
{
    public DeleteCustomerValidator()
    {
        RuleFor(x => x.CustomerId)
            .NotEmpty().WithMessage("El identificador del cliente es requerido.");
    }
}
