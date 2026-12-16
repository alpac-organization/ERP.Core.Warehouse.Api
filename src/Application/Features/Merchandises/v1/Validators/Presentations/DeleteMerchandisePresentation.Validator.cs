using FluentValidation;
using ERP.Core.Application.Commons.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Commands.Presentations;
namespace ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Validators.Presentations;
public class DeleteMerchandisePresentationValidator : BaseRequestValidator<DeleteMerchandisePresentationCommand>
{
    public DeleteMerchandisePresentationValidator(){ RuleFor(x=>x.MerchandiseId).NotEmpty(); RuleFor(x=>x.MerchandisePresentationId).NotEmpty(); }
}
