using FluentValidation;
using ERP.Core.Application.Commons.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Queries;

namespace ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Validators;

public class GetCustomerByIdValidator : BaseRequestValidator<GetCustomerDetailQuery>
{
    public GetCustomerByIdValidator()
    {
        RuleFor(x => x.CustomerId)
            .NotEmpty().WithMessage("El identificador del cliente es requerido.");
    }
}
