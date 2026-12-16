using FluentValidation;
using ERP.Core.Application.Commons.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Queries;

namespace ERP.Core.Warehouse.Api.Application.Features.Merchandises.v1.Validators;
public class GetMerchandiseByIdValidator : BaseRequestValidator<GetMerchandiseByIdQuery>
{
    public GetMerchandiseByIdValidator() { RuleFor(x => x.MerchandiseId).NotEmpty(); }
}
