using FluentValidation;
using ERP.Core.Application.Commons.Bases;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Warehouse.Api.Application.Features.InventoryAdjustments.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.InventoryAdjustments.v1.Validators
{
    public class CreateInventoryAdjustmentRequestValidator : BaseRequestValidator<CreateInventoryAdjustmentRequestCommand>
    {
        public CreateInventoryAdjustmentRequestValidator()
        {
            RuleFor(x => x.PhysicalCountId)
                .NotEmpty()
                .WithMessage("El identificador del levantamiento físico es obligatorio.");

            RuleFor(x => x.PhysicalCountLineId)
                .NotEmpty()
                .WithMessage("El identificador de la línea del levantamiento es obligatorio.");

            RuleFor(x => x.Reason)
                .IsInEnum()
                .WithMessage("El motivo de ajuste no es válido.");

            RuleFor(x => x.Justification)
                .NotEmpty()
                .WithMessage("La justificación del ajuste es obligatoria.")
                .MaximumLength(1000)
                .WithMessage("La justificación no puede exceder los 1000 caracteres.");

            When(x => x.Reason is InventoryAdjustmentReason.Damage or InventoryAdjustmentReason.HandlingDispatch, () =>
            {
                RuleFor(x => x.DeductibleType)
                    .NotNull()
                    .WithMessage("Debe seleccionar a quién aplica el deducible (Colaborador, Empresa o Terceros).")
                    .IsInEnum()
                    .WithMessage("El tipo de deducible no es válido.");
            });

            When(x =>
                x.Reason is InventoryAdjustmentReason.Damage or InventoryAdjustmentReason.HandlingDispatch &&
                x.DeductibleType == InventoryAdjustmentDeductibleType.Collaborator, () =>
            {
                RuleFor(x => x.CollaboratorId)
                    .NotNull()
                    .NotEqual(Guid.Empty)
                    .WithMessage("Para deducible a colaborador debe seleccionar al colaborador responsable.");

                RuleFor(x => x.ChargeJustification)
                    .NotEmpty()
                    .WithMessage("Para deducible a colaborador debe ingresar la justificación del cargo.")
                    .MaximumLength(1000)
                    .WithMessage("La justificación del cargo no puede exceder los 1000 caracteres.");
            });
        }
    }
}
