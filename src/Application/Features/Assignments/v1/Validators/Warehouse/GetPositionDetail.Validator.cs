using FluentValidation;
using ERP.Core.Application.Commons.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Queries.Warehouse;

namespace ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Validators.Warehouse;

public class GetPositionDetailValidator : BaseRequestValidator<GetPositionDetailQuery>
{
    public GetPositionDetailValidator()
    {
        RuleFor(x => x.PositionId)
            .NotEmpty().WithMessage("El Id de la posición es requerido");
    }
}