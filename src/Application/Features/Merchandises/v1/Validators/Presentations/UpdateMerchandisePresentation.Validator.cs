using FluentValidation;
using ERP.Core.Application.Commons.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Commands.Presentations;
namespace ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Validators.Presentations;
public class UpdateMerchandisePresentationValidator : BaseRequestValidator<UpdateMerchandisePresentationCommand>
{
    public UpdateMerchandisePresentationValidator()
    {
        RuleFor(x => x.MerchandiseId).NotEmpty();
        RuleFor(x => x.MerchandisePresentationId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
    }
}
