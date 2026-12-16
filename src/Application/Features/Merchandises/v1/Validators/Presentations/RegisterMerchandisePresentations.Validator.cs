using FluentValidation;
using ERP.Core.Application.Commons.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Commands.Presentations;
namespace ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Validators.Presentations;
public class RegisterMerchandisePresentationsValidator : BaseRequestValidator<RegisterMerchandisePresentationsCommand>
{
    public RegisterMerchandisePresentationsValidator()
    {
        RuleFor(x => x.MerchandiseId).NotEmpty();
        RuleFor(x => x.Presentations).NotNull().Must(p => p is { Count: > 0 }).WithMessage("Debe indicar al menos una presentación.");
        RuleForEach(x => x.Presentations).ChildRules(item => item.RuleFor(x => x.Name).NotEmpty().MaximumLength(200));
    }
}
