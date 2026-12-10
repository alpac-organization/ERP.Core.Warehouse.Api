using ERP.Core.Application.Commons.Bases;
using ERP.Core.Database.Domain.Enums;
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
                || !string.IsNullOrWhiteSpace(x.TradeName)
                || !string.IsNullOrWhiteSpace(x.IdentificationNumber)
                || x.CustomerType.HasValue
                || x.IdentificationType.HasValue
                || x.TaxRegime.HasValue
                || x.ClearTaxRegime
                || x.AgencyId.HasValue
                || x.ClearAgency
                || x.CreditDays.HasValue
                || x.GraceDays.HasValue
                || x.Address is not null
                || x.Contacts is not null
                || x.CostCenterIds is not null
                || x.NewAttachments is { Count: > 0 }
                || x.AttachmentIdsToDelete is { Count: > 0 })
            .WithMessage("Debe proporcionar al menos un campo para actualizar.");

        When(x => !string.IsNullOrWhiteSpace(x.LegalName), () =>
        {
            RuleFor(x => x.LegalName!)
                .MaximumLength(200).WithMessage("El nombre de cliente no puede superar los 200 caracteres.");
        });

        When(x => x.TradeName is not null, () =>
        {
            RuleFor(x => x.TradeName!)
                .MaximumLength(200).WithMessage("El nombre comercial no puede superar los 200 caracteres.");
        });

        When(x => !string.IsNullOrWhiteSpace(x.IdentificationNumber), () =>
        {
            RuleFor(x => x.IdentificationNumber!)
                .MaximumLength(14).WithMessage("El número de identificación no puede superar los 14 caracteres.");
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

        When(x => x.TaxRegime.HasValue, () =>
        {
            RuleFor(x => x.TaxRegime!.Value)
                .IsInEnum().WithMessage("El régimen fiscal no es válido.");
        });

        When(x => x.TaxRegime.HasValue && x.CustomerType.HasValue, () =>
        {
            RuleFor(x => x)
                .Must(x => IsTaxRegimeValid(x.CustomerType!.Value, x.TaxRegime))
                .WithMessage("El régimen fiscal no corresponde al tipo de cliente.");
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

        When(x => x.Address is not null, () =>
        {
            RuleFor(x => x.Address!)
                .MaximumLength(300).WithMessage("La dirección no puede superar los 300 caracteres.");
        });

        RuleFor(x => x.CostCenterIds)
            .Must(ids => ids is null || ids.Distinct().Count() == ids.Count)
            .WithMessage("Los centros de costo no deben estar duplicados.");

        When(x => x.Contacts is not null, () =>
        {
            RuleForEach(x => x.Contacts).ChildRules(contact =>
            {
                contact.RuleFor(c => c.Name)
                    .NotEmpty().WithMessage("El nombre del contacto es requerido.")
                    .MaximumLength(100).WithMessage("El nombre del contacto no puede superar los 100 caracteres.");

                contact.RuleFor(c => c.Position)
                    .MaximumLength(100).WithMessage("El cargo del contacto no puede superar los 100 caracteres.");

                contact.RuleForEach(c => c.Phones).ChildRules(phone =>
                {
                    phone.RuleFor(p => p.Number)
                        .NotEmpty().WithMessage("El número de teléfono es requerido.")
                        .MaximumLength(30).WithMessage("El número de teléfono no puede superar los 30 caracteres.");

                    phone.RuleFor(p => p.Label)
                        .MaximumLength(50).WithMessage("La etiqueta del teléfono no puede superar los 50 caracteres.");
                });

                contact.RuleForEach(c => c.Emails).ChildRules(email =>
                {
                    email.RuleFor(e => e.Email)
                        .NotEmpty().WithMessage("El correo es requerido.")
                        .MaximumLength(150).WithMessage("El correo no puede superar los 150 caracteres.")
                        .EmailAddress().WithMessage("El correo no es válido.");

                    email.RuleFor(e => e.Label)
                        .MaximumLength(50).WithMessage("La etiqueta del correo no puede superar los 50 caracteres.");
                });
            });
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

    private static bool IsTaxRegimeValid(CustomerType customerType, TaxRegimeType? taxRegime)
    {
        if (!taxRegime.HasValue) return true;

        return customerType switch
        {
            CustomerType.Juridical => taxRegime == TaxRegimeType.GeneralJuridical,
            CustomerType.Natural => taxRegime is TaxRegimeType.GeneralNatural or TaxRegimeType.SimplifiedQuotaFixedNatural,
            _ => false
        };
    }
}
