using FluentValidation;
using ERP.Core.Application.Commons.Bases;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Validators;

public class RegisterCustomerValidator : BaseRequestValidator<RegisterCustomerCommand>
{
    public RegisterCustomerValidator()
    {
        RuleFor(c => c.LegalName)
            .NotEmpty().WithMessage("El nombre del Cliente es requerido.")
            .MaximumLength(200).WithMessage("El nombre de cliente no puede superar los 200 caracteres.");

        RuleFor(c => c.TradeName)
            .MaximumLength(200).WithMessage("El nombre comercial no puede superar los 200 caracteres.");

        RuleFor(c => c.IdentificationNumber)
            .MaximumLength(14).WithMessage("El número de identificación no puede superar los 14 caracteres.");

        RuleFor(c => c.CustomerType)
            .IsInEnum().WithMessage("El tipo de cliente no es válido.");

        RuleFor(c => c.IdentificationType)
            .IsInEnum().When(c => c.IdentificationType.HasValue)
            .WithMessage("El tipo de identificación no es válido.");

        RuleFor(c => c.TaxRegime)
            .IsInEnum().When(c => c.TaxRegime.HasValue)
            .WithMessage("El régimen fiscal no es válido.");

        RuleFor(c => c)
            .Must(c => IsTaxRegimeValid(c.CustomerType, c.TaxRegime))
            .WithMessage("El régimen fiscal no corresponde al tipo de cliente.")
            .When(c => c.TaxRegime.HasValue);

        RuleFor(c => c.CreditDays)
            .GreaterThanOrEqualTo(0).WithMessage("Los días de crédito no pueden ser negativos.");

        RuleFor(c => c.GraceDays)
            .GreaterThanOrEqualTo(0).WithMessage("Los días de gracia no pueden ser negativos.");

        RuleFor(c => c.Address)
            .MaximumLength(300).WithMessage("La dirección no puede superar los 300 caracteres.");

        RuleFor(c => c.CostCenterIds)
            .Must(ids => ids is null || ids.Distinct().Count() == ids.Count)
            .WithMessage("Los centros de costo no deben estar duplicados.");

        RuleForEach(c => c.Contacts).ChildRules(contact =>
        {
            contact.RuleFor(x => x.Name)
                .NotEmpty().WithMessage("El nombre del contacto es requerido.")
                .MaximumLength(100).WithMessage("El nombre del contacto no puede superar los 100 caracteres.");

            contact.RuleFor(x => x.Position)
                .MaximumLength(100).WithMessage("El cargo del contacto no puede superar los 100 caracteres.");

            contact.RuleForEach(x => x.Phones).ChildRules(phone =>
            {
                phone.RuleFor(p => p.Number)
                    .NotEmpty().WithMessage("El número de teléfono es requerido.")
                    .MaximumLength(30).WithMessage("El número de teléfono no puede superar los 30 caracteres.");

                phone.RuleFor(p => p.Label)
                    .MaximumLength(50).WithMessage("La etiqueta del teléfono no puede superar los 50 caracteres.");
            });

            contact.RuleForEach(x => x.Emails).ChildRules(email =>
            {
                email.RuleFor(e => e.Email)
                    .NotEmpty().WithMessage("El correo es requerido.")
                    .MaximumLength(150).WithMessage("El correo no puede superar los 150 caracteres.")
                    .EmailAddress().WithMessage("El correo no es válido.");

                email.RuleFor(e => e.Label)
                    .MaximumLength(50).WithMessage("La etiqueta del correo no puede superar los 50 caracteres.");
            });
        });

        RuleForEach(c => c.Attachments).ChildRules(attachment =>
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
