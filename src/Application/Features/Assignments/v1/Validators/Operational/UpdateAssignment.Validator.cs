using FluentValidation;
using ERP.Core.Application.Commons.Bases;
using ERP.Core.Warehouse.Api.Application.Helpers.Assignments;
using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Commands.Operational;
using ERP.Core.Database.Domain.Enums;

namespace ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Validators.Operational
{
    public class UpdateAssignmentValidator : BaseRequestValidator<UpdateAssignmentCommand>
    {
        public UpdateAssignmentValidator()
        {
            RuleFor(x => x.AssignmentId)
                .NotEmpty()
                .WithMessage("El ID de la asignación es requerido");

            RuleFor(x => x.OperationalOrderId)
                .NotEmpty()
                .WithMessage("El ID de la orden operativa es requerido");

            When(x => x.Merchandises != null, () =>
            {
                RuleForEach(x => x.Merchandises).ChildRules(m =>
                {
                    m.When(m => !m.IsDeleted, () =>
                    {
                        m.RuleFor(m => m.Collaborators)
                            .Must((model, _) => !AssignmentCompletenessHelper.HasCrewConflict(model))
                            .WithMessage("No se pueden enviar colaboradores propios y cuadrilla tercerizada en la misma mercadería.");

                        m.RuleFor(m => m.EquipmentId)
                            .Must((model, _) => !AssignmentCompletenessHelper.HasMachineryConflict(model))
                            .WithMessage("No se puede enviar maquinaria propia (equipment_id) y maquinaria tercerizada en la misma mercadería.");

                        m.RuleFor(m => m.HasOutsourcedCrew)
                            .Equal(m => m.OutsourcedCrews != null && m.OutsourcedCrews.Count > 0)
                            .WithMessage("Debe indicar si la asignación cuenta con cuadrilla tercerizada y enviar el detalle.");

                        m.RuleFor(m => m.HasOutsourcedMachinery)
                            .Equal(m => m.OutsourcedMachineries != null && m.OutsourcedMachineries.Count > 0)
                            .WithMessage("Debe indicar si la asignación cuenta con maquinaria tercerizada y enviar el detalle.");

                        m.When(m => m.Collaborators is { Count: > 0 }, () =>
                        {
                            m.RuleForEach(m => m.Collaborators).ChildRules(c =>
                            {
                                c.RuleFor(c => c.CollaboratorId)
                                    .NotEmpty().WithMessage("El ID del colaborador es requerido");
                                c.RuleFor(c => c.Role)
                                    .IsInEnum().WithMessage("El rol debe ser un valor de enum válido");
                            });

                            m.RuleFor(m => m.Collaborators)
                                .Must(c => c!.Select(x => x.CollaboratorId).Distinct().Count() == c.Count)
                                .WithMessage("No se puede repetir un colaborador en la misma mercadería.");
                        });

                        m.When(m => m.Collaborators is { } && m.Collaborators.Count(c => c.Role == AssignmentCollaboratorsRoles.ForkliftOperator) > 1, () =>
                        {
                            m.RuleFor(m => m.Collaborators)
                                .Must(_ => false)
                                .WithMessage("Solo se permite un operador de montacargas por mercadería.");
                        });

                        m.When(m => m.OutsourcedMachineries is { Count: > 0 }, () =>
                        {
                            m.RuleForEach(m => m.OutsourcedMachineries).ChildRules(cm =>
                            {
                                cm.RuleFor(cm => cm.Type)
                                    .IsInEnum().When(cm => cm.Type.HasValue)
                                    .WithMessage("El tipo de maquinaria tercerizada debe ser un valor de enum válido");
                            });
                        });
                    });

                    m.When(m => m.IsDeleted, () =>
                    {
                        m.RuleFor(m => m.AssignmentMerchandiseId)
                            .NotNull()
                            .WithMessage("El ID de la mercadería a eliminar es requerido.");
                    });
                });
            });
        }
    }
}
