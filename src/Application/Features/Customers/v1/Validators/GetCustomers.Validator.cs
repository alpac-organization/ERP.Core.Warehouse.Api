using ERP.Core.Application.Commons.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Queries;
using FluentValidation;

namespace ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Validators
{
    public class GetCustomersValidator : BaseRequestValidator<GetCustomersQuery>
    {
        public GetCustomersValidator()
        {
            RuleFor(x => x.PageNumber)
                .GreaterThan(0).WithMessage("El número de página debe ser mayor a 0.");

            RuleFor(x => x.PageSize)
                .GreaterThan(0).WithMessage("El tamaño de página debe ser mayor a 0.")
                .LessThanOrEqualTo(100).WithMessage("El tamaño de página no puede superar 100.");

            RuleFor(x => x.LegalName)
                .MaximumLength(500).WithMessage("El nombre es demasiado largo.");

            RuleFor(x => x.IdentificationNumber)
                .MaximumLength(100).WithMessage("La identificación es demasiado larga.");

            RuleFor(x => x.CustomerType)
                .MaximumLength(50).WithMessage("El tipo de cliente es inválido.");
        }
    }
}