using FluentValidation;
using ERP.Core.Application.Commons.Bases;
using ERP.Core.Application.Commons.Utils;
using ERP.Core.Warehouse.Api.Application.Features.ReceptionEntrance.v1.Queries;

namespace ERP.Core.Warehouse.Api.Application.Features.ReceptionEntrance.v1.Validators;

public class GetReceptionEntrancesValidator : BaseRequestValidator<GetReceptionEntrancesQuery>
{
    public GetReceptionEntrancesValidator()
    {
        RuleFor(x => x.Date)
            .Must(date => !date.HasValue || date.Value <= DateOnly.FromDateTime(NicaraguaTime.Now()))
            .WithMessage("La fecha a filtrar no puede ser futura.");
    }
}
