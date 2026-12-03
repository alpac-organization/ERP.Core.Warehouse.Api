using FluentValidation;
using ERP.Core.Application.Commons.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Validators;

public class RegisterCustomerValidator : BaseRequestValidator<RegisterCustomerCommand>
{
    public RegisterCustomerValidator()
    {
        RuleFor(c => c.LegalName)
            .NotEmpty().WithMessage("El nombre del Cliente es requerido.")
            .MaximumLength(200).WithMessage("El nombre de cliente no puede superar los 200 caracteres.");

        RuleFor(c => c.IdentificationNumber)
            .MaximumLength(20).WithMessage("El número de identificación no puede superar los 20 caracteres.");

        RuleFor(c => c.CustomerType)
            .IsInEnum().WithMessage("El tipo de cliente no es válido.");

        RuleFor(c => c.IdentificationType)
            .IsInEnum().WithMessage("El tipo de identificación no es válido.");

        RuleFor(c => c.CreditDays)
            .GreaterThanOrEqualTo(0).WithMessage("Los días de crédito no pueden ser negativos.");

        RuleFor(c => c.GraceDays)
            .GreaterThanOrEqualTo(0).WithMessage("Los días de gracia no pueden ser negativos.");

        RuleFor(c => c.Phone)
            .MaximumLength(50).WithMessage("El teléfono no puede superar los 50 caracteres.");

        RuleFor(c => c.Address)
            .MaximumLength(300).WithMessage("La dirección no puede superar los 300 caracteres.");

        RuleFor(c => c.ContactName)
            .MaximumLength(100).WithMessage("El nombre de contacto no puede superar los 100 caracteres.");

        RuleFor(c => c.ContactEmail)
            .MaximumLength(150).WithMessage("El correo de contacto no puede superar los 150 caracteres.")
            .EmailAddress().WithMessage("El correo de contacto no es válido.");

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
}
