using FluentValidation;
using ERP.Core.Application.Commons.Bases;
using ERP.Core.Warehouse.Api.Application.Features.PurchaseOrders.v1.Queries;

namespace ERP.Core.Warehouse.Api.Application.Features.PurchaseOrders.v1.Validators
{
    public class GetPurchaseOrderDocumentValidator : BaseRequestValidator<GetPurchaseOrderDocumentQuery>
    {
        public GetPurchaseOrderDocumentValidator()
        {
            RuleFor(x => x.PurchaseOrderId)
                .NotEmpty()
                .WithMessage("El identificador de la orden de compra es requerido.");

            RuleFor(x => x.DocumentType)
                .IsInEnum()
                .WithMessage("El tipo de documento de la orden de compra no es válido.");
        }
    }
}
