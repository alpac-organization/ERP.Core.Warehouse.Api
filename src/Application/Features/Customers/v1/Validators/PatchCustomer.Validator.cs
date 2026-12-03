using ERP.Core.Application.Commons.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Commands;
using FluentValidation;

namespace ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Validators;

public class PatchCustomerValidator : BaseRequestValidator<PatchCustomerCommand>
{
    public PatchCustomerValidator()
    {
        RuleFor(x => x.CustomerId)
            .NotEmpty().WithMessage("El identificador del cliente es requerido.");

        RuleFor(x => x)
            .Must(x => !string.IsNullOrWhiteSpace(x.LegalName)
                || !string.IsNullOrWhiteSpace(x.IdentificationNumber)
                || x.CustomerType.HasValue
                || x.IdentificationType.HasValue
                || x.AgencyId.HasValue
                || x.ClearAgency
                || x.CreditDays.HasValue
                || x.GraceDays.HasValue
                || x.Phone is not null
                || x.Address is not null
                || x.ContactName is not null
                || x.ContactEmail is not null
                || x.NewAttachments is { Count: > 0 }
                || x.AttachmentIdsToDelete is { Count: > 0 })
            .WithMessage("Debe proporcionar al menos un campo para actualizar.");

        When(x => !string.IsNullOrWhiteSpace(x.LegalName), () =>
        {
            RuleFor(x => x.LegalName!)
                .MaximumLength(200).WithMessage("El nombre de cliente no puede superar los 200 caracteres.");
        });

        When(x => !string.IsNullOrWhiteSpace(x.IdentificationNumber), () =>
        {
            RuleFor(x => x.IdentificationNumber!)
                .MaximumLength(20).WithMessage("El número de identificación no puede superar los 20 caracteres.");
        });

        When(x => x.CustomerType.HasValue, () =>
        {
            RuleFor(x => x.CustomerType!.Value)
                .IsInEnum().WithMessage("El tipo de cliente no es válido.");
        });

        When(x => x.IdentificationType.HasValue, () =>
        {
            RuleFor(x => x.IdentificationType!.Value)
                .IsInEnum().WithMessage("El tipo de identificación no es válido.");
        });

        When(x => x.CreditDays.HasValue, () =>
        {
            RuleFor(x => x.CreditDays!.Value)
                .GreaterThanOrEqualTo(0).WithMessage("Los días de crédito no pueden ser negativos.");
        });

        When(x => x.GraceDays.HasValue, () =>
        {
            RuleFor(x => x.GraceDays!.Value)
                .GreaterThanOrEqualTo(0).WithMessage("Los días de gracia no pueden ser negativos.");
        });

        When(x => x.Phone is not null, () =>
        {
            RuleFor(x => x.Phone!)
                .MaximumLength(50).WithMessage("El teléfono no puede superar los 50 caracteres.");
        });

        When(x => x.Address is not null, () =>
        {
            RuleFor(x => x.Address!)
                .MaximumLength(300).WithMessage("La dirección no puede superar los 300 caracteres.");
        });

        When(x => x.ContactName is not null, () =>
        {
            RuleFor(x => x.ContactName!)
                .MaximumLength(100).WithMessage("El nombre de contacto no puede superar los 100 caracteres.");
        });

        When(x => x.ContactEmail is not null, () =>
        {
            RuleFor(x => x.ContactEmail!)
                .MaximumLength(150).WithMessage("El correo de contacto no puede superar los 150 caracteres.")
                .EmailAddress().WithMessage("El correo de contacto no es válido.");
        });

        RuleForEach(x => x.NewAttachments).ChildRules(attachment =>
        {
            attachment.RuleFor(a => a.FileName)
                .NotEmpty().WithMessage("El nombre del archivo es requerido.")
                .MaximumLength(255).WithMessage("El nombre del archivo no puede superar los 255 caracteres.");

            attachment.RuleFor(a => a.FileType)
                .NotEmpty().WithMessage("El tipo de adjunto es requerido.")
                .Must(t => t == "image" || t == "document")
                .WithMessage("El tipo de adjunto debe ser 'image' o 'document'.");

            attachment.RuleFor(a => a.FileBase64)
                .NotEmpty().WithMessage("El archivo en base64 es requerido.");
        });

        RuleForEach(x => x.AttachmentIdsToDelete)
            .NotEmpty().WithMessage("El identificador de adjunto a eliminar no puede estar vacío.");
    }
}
