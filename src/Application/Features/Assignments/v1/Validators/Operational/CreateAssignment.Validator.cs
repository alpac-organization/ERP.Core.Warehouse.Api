using FluentValidation;
using ERP.Core.Application.Commons.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Commands.Operational;
using ERP.Core.Database.Domain.Enums;

namespace ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Validators.Operational
{
    public class CreateAssignmentValidator : BaseRequestValidator<CreateAssignmentCommand>
    {
        public CreateAssignmentValidator()
        {
            RuleFor(x => x.OperationalOrderId)
                .NotEmpty().WithMessage("El ID de la orden operativa es requerido");

            RuleFor(x => x.Observations)
                .NotEmpty().WithMessage("Indique un comentario para el bodegero");

            RuleFor(x => x.Merchandises)
                .NotEmpty().WithMessage("Debe enviar al menos una mercadería");

            RuleForEach(x => x.Merchandises).ChildRules(m =>
            {
                m.RuleFor(m => m.WarehouseId)
                    .NotEmpty().WithMessage("La bodega destino es obligatoria")
                    .When(m => m.DestinationType == DestinationType.Warehouse);

                m.RuleFor(m => m.DestinationType)
                    .NotNull().WithMessage("El lugar de destino de la mercancía es obligatorio");

                m.RuleFor(m => m.HasOutsourcedCrew)
                    .NotNull().WithMessage("Debe indicar si la asignación cuenta con personal externo (cuadrilla).");

                m.RuleFor(m => m.HasOutsourcedMachinery)
                    .NotNull().WithMessage("Debe indicar si la asignación cuenta con maquinaria externa.");

                m.RuleFor(m => m.OutsourcedCrewCount)
                    .NotNull().GreaterThan(0)
                    .When(m => m.HasOutsourcedCrew == true)
                    .WithMessage("La cantidad de personal externo debe ser mayor que cero.");

                m.When(m => m.AssignedCollaborators.Count > 0, () =>
                {
                    m.RuleForEach(m => m.AssignedCollaborators).ChildRules(c =>
                    {
                        c.RuleFor(c => c.CollaboratorId)
                            .NotEmpty().WithMessage("El ID del colaborador es requerido");
                        c.RuleFor(c => c.Role)
                            .IsInEnum().WithMessage("El rol debe ser un valor de enum válido");
                    });
                });

                m.When(m => m.AssignedCollaborators.Count(c => c.Role == AssignmentCollaboratorsRoles.ForkliftOperator) > 1, () =>
                {
                    m.RuleFor(m => m.AssignedCollaborators)
                        .Must(_ => false)
                        .WithMessage("Solo se permite un operador de montacargas por mercadería.");
                });
            });
        }
    }
}
