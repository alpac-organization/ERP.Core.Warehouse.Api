using FluentValidation;
using ERP.Core.Application.Commons.Bases;
using ERP.Core.Warehouse.Api.Application.Features.OperationalOrders.v1.Queries;

namespace ERP.Core.Warehouse.Api.Application.Features.OperationalOrders.v1.Validators
{
    public class GetAvailableOperationalOrdersForAssignmentValidator : BaseRequestValidator<GetAvailableOperationalOrdersForAssignmentQuery>
    {
        public GetAvailableOperationalOrdersForAssignmentValidator()
        {
            RuleFor(x => x.PoCode)
                .NotEmpty()
                .WithMessage("El código de la PO de cliente no debe ser vacío.")
                .When(x => x.PoCode is not null);

            RuleFor(x => x.PageNumber)
                .GreaterThan(0).WithMessage("El número de página debe ser mayor a 0");

            RuleFor(x => x.PageSize)
                .GreaterThan(0).WithMessage("El tamaño de página debe ser mayor a 0")
                .LessThanOrEqualTo(100).WithMessage("El tamaño de página no puede ser mayor a 100");
        }
    }
}
