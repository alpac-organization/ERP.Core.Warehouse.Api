using FluentValidation;
using ERP.Core.Application.Commons.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Validators;
public class DeleteMerchandiseValidator : BaseRequestValidator<DeleteMerchandiseCommand>
{
    public DeleteMerchandiseValidator() { RuleFor(x => x.MerchandiseId).NotEmpty(); }
}
