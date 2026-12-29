using MediatR;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Operations;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Commons.Mappings;
using ERP.Core.Warehouse.Api.Application.Helpers.Assignments;
using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Commands.Operational;

namespace ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Handlers.Operational;

public class UpdateAssignmentHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager) : BaseValidatorHandler<UpdateAssignmentCommand, Unit>(_unitOfWork, _errorManager)
{
    public override async Task<Unit> Handle(UpdateAssignmentCommand request, CancellationToken cancellationToken)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);
        if (!access.IsSuccess)
        {
            return access.ErrorResponse!;
        }

        var assignment = await _unitOfWork.AssignmentOperationals.Entities
            .Include(ao => ao.AssignmentMerchandises)
                .ThenInclude(m => m.Collaborators)
            .Include(ao => ao.AssignmentMerchandises)
                .ThenInclude(m => m.StockPlacements)
            .Include(ao => ao.AssignmentMerchandises)
                .ThenInclude(m => m.Codes)
            .Include(ao => ao.OperationalOrder)
            .FirstOrDefaultAsync(a => a.Id == request.AssignmentId, cancellationToken);

        if (assignment is null || !assignment.IsActive || assignment.DeletedAt != null)
        {
            return _errorManager.ThrowNotFound<Unit>("La asignación no existe", "ERP:NOT_FOUND_ASSIGNMENT");
        }

        if (assignment.OperationalOrderId != request.OperationalOrderId)
        {
            return _errorManager.ThrowBadRequest<Unit>(
                "La asignacion operativa no pertenece a la orden operativa indicada",
                "ERP:ASSIGNMENT_OPERATIONAL_ORDER_MISMATCH");
        }

        if (assignment.OperationalOrder.CompanyId != request.CompanyId)
        {
            return _errorManager.ThrowForbidden<Unit>(
                "No tienes acceso a la asignación seleccionada", "ERP:ASSIGNMENT_OPERATIONAL_COMPANY_MISMATCH");
        }

        #region Bloqueo Patch
        var hasAdvanced = assignment.Status is AssignmentOperationalStatus.InProgress
            or AssignmentOperationalStatus.OnHold
            or AssignmentOperationalStatus.Downloaded
            || assignment.AssignmentMerchandises.Any(m =>
                m.Status is AssignmentOperationalStatus.InProgress
                or AssignmentOperationalStatus.OnHold
                or AssignmentOperationalStatus.Downloaded
                || m.StockPlacements.Count > 0
                || m.Codes.Count > 0);

        if (hasAdvanced)
        {
            return _errorManager.ThrowBadRequest<Unit>(
                "No se puede editar la asignación porque ya avanzó en el flujo operativo",
                "ERP:ASSIGNMENT_ALREADY_IN_PROGRESS");
        }
        #endregion Bloqueo Patch

        var now = DateTime.UtcNow;

        // Assignment-level
        if (request.Observations != null)
        {
            assignment.Observations = request.Observations;
        }

        // Merchandises sync
        if (request.Merchandises != null)
        {
            var existingById = assignment.AssignmentMerchandises.ToDictionary(m => m.Id);
            var touchedExistingIds = new HashSet<Guid>();

            foreach (var item in request.Merchandises)
            {
                if (item is null) continue;

                AssignmentCompletenessHelper.NormalizeCollections(new CreateAssignmentCommand
                {
                    Merchandises = item is null ? [] : [item]
                });

                // Soft delete explícito
                if (item!.IsDeleted)
                {
                    if (!item.AssignmentMerchandiseId.HasValue
                        || !existingById.TryGetValue(item.AssignmentMerchandiseId.Value, out var toDelete))
                    {
                        return _errorManager.ThrowBadRequest<Unit>(
                            "La mercadería a eliminar no existe en la asignación",
                            "ERP:ASSIGNMENT_MERCHANDISE_NOT_FOUND");
                    }

                    toDelete.IsActive = false;
                    toDelete.DeletedAt = now;
                    foreach (var collab in toDelete.Collaborators.Where(c => c.DeletedAt == null))
                    {
                        collab.IsActive = false;
                        collab.DeletedAt = now;
                    }
                    touchedExistingIds.Add(toDelete.Id);
                    continue;
                }

                // Validar referencias de catálogo
                var validation = await ValidateMerchandiseReferencesAsync(item, request, access, cancellationToken);
                if (validation is not null)
                {
                    return validation.Value;
                }

                // No permitir mezclar propio y tercerizado dentro de la MISMA categoría.
                // (Propio/tercerizado entre categorías distintas sí está permitido.)
                var hasOutsourcedCrewRows = item.OutsourcedCrews is { Count: > 0 };
                var hasOutsourcedMachineryRows = item.OutsourcedMachineries is { Count: > 0 };

                // El FE envía colaboradores solo cuando cambian (undefined->default [] en C#); [] no se usa como "borrar todo".
                var collaboratorsTouched = item.Collaborators is { Count: > 0 };
                var effectiveOwnCollaborators = collaboratorsTouched
                    ? item.Collaborators!.Any(c => !c.IsDeleted)
                    : (item.AssignmentMerchandiseId.HasValue
                        && existingById.TryGetValue(item.AssignmentMerchandiseId.Value, out var existingForCollab)
                        && existingForCollab.Collaborators.Any(c => c.IsActive && c.DeletedAt == null));

                if (effectiveOwnCollaborators && hasOutsourcedCrewRows)
                {
                    return _errorManager.ThrowBadRequest<Unit>(
                        "No se puede combinar colaboradores propios con cuadrilla tercerizada.",
                        "ERP:ASSIGNMENT_CREW_CONFLICT");
                }

                // OutsourcedMachineries != null (incl. lista vacía) o flag/equipmentId => el patch gestiona el recurso.
                var equipmentResourceTouched =
                    item.EquipmentId.HasValue
                    || item.HasOutsourcedMachinery
                    || item.OutsourcedMachineries != null;

                var effectiveEquipmentId = item.EquipmentId
                    ?? (item.AssignmentMerchandiseId.HasValue
                        && existingById.TryGetValue(item.AssignmentMerchandiseId.Value, out var existingForEquip)
                        && !equipmentResourceTouched
                        ? existingForEquip.EquipmentId
                        : null);

                if (effectiveEquipmentId.HasValue && hasOutsourcedMachineryRows)
                {
                    return _errorManager.ThrowBadRequest<Unit>(
                        "No se puede combinar equipo propio con maquinaria tercerizada.",
                        "ERP:ASSIGNMENT_MACHINERY_CONFLICT");
                }

                // Editar existente
                if (item.AssignmentMerchandiseId.HasValue
                    && existingById.TryGetValue(item.AssignmentMerchandiseId.Value, out var existing))
                {
                    ApplyMerchandiseFields(existing, item);
                    await SyncCollaboratorsAsync(existing, item, access, request, cancellationToken, now);
                    if (item.OutsourcedCrews != null || item.OutsourcedMachineries != null)
                    {
                        existing.HasOutsourcedCrew = item.OutsourcedCrews is { Count: > 0 };
                        existing.HasOutsourcedMachinery = item.OutsourcedMachineries is { Count: > 0 };
                        existing.AdditionalData = AssignmentCompletenessHelper.BuildAdditionalData(item, existing.AdditionalData);
                    }
                    touchedExistingIds.Add(existing.Id);
                    continue;
                }

                // Crear nueva
                var isOrderComplete = AssignmentCompletenessHelper.IsOperationalOrderInfoComplete(assignment.OperationalOrder);
                var newMerchandise = item.ToAssignmentMerchandiseEntity(assignment.Id, isOrderComplete);
                newMerchandise.AdditionalData = AssignmentCompletenessHelper.BuildAdditionalData(item);

                await _unitOfWork.AssignmentMerchandises.RegisterAssignmentMerchandise(newMerchandise);
                assignment.AssignmentMerchandises.Add(newMerchandise);

                foreach (var collaborator in item.Collaborators ?? [])
                {
                    var assignmentCollaborator = new AssignmentCollaborators
                    {
                        Id = Guid.NewGuid(),
                        IsActive = true,
                        Role = collaborator.Role,
                        CreatedByUserId = access.Profile!.UserId,
                        CollaboratorId = collaborator.CollaboratorId,
                        AssignmentMerchandiseId = newMerchandise.Id
                    };
                    await _unitOfWork.AssignmentCollaborators.AssignCollaborator(assignmentCollaborator);
                    newMerchandise.Collaborators.Add(assignmentCollaborator);
                }
            }
        }

        // Recalcular flags de la asignación
        var activeMerchandises = assignment.AssignmentMerchandises
            .Where(m => m.IsActive && m.DeletedAt == null)
            .ToList();

        assignment.HasCollaboratorsAssigned = activeMerchandises.Any(m =>
            m.Collaborators.Any(c => c.IsActive && c.
DeletedAt == null)
            || m.HasOutsourcedCrew);
        assignment.HasEquipmentAssigned = activeMerchandises.Any(m =>
            m.EquipmentId.HasValue || m.HasOutsourcedMachinery);

        var isOperationalOrderInfoComplete = AssignmentCompletenessHelper.IsOperationalOrderInfoComplete(assignment.OperationalOrder);

        if (isOperationalOrderInfoComplete && assignment.OperationalOrder.Status == OperationalOrderStatus.PendingDocument)
        {
            assignment.OperationalOrder.Status = OperationalOrderStatus.Assignment;
            await _unitOfWork.OperationalOrders.UpdateAsync(assignment.OperationalOrder);
        }

        AssignmentCompletenessHelper.RecomputeStatuses(assignment, isOperationalOrderInfoComplete);

        await _unitOfWork.AssignmentOperationals.UpdateAsync(assignment);
        foreach (var merchandise in assignment.AssignmentMerchandises)
        {
            await _unitOfWork.AssignmentMerchandises.UpdateAsync(merchandise);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }

    private async System.Threading.Tasks.Task<Unit?> ValidateMerchandiseReferencesAsync(
        UpdateAssignmentMerchandiseCommand item, UpdateAssignmentCommand request,
        dynamic access, CancellationToken cancellationToken)
    {
        if (item.MerchandiseId.HasValue && !await _unitOfWork.Merchandises.Entities.AsNoTracking()
            .AnyAsync(x => x.Id == item.MerchandiseId.Value, cancellationToken))
        {
            return _errorManager.ThrowBadRequest<Unit>("La mercadería indicada no existe", "ERP:MERCHANDISE_NOT_FOUND");
        }

        if (item.MerchandisePresentationId.HasValue && !await _unitOfWork.MerchandisePresentations.Entities.AsNoTracking()
            .AnyAsync(x => x.Id == item.MerchandisePresentationId.Value, cancellationToken))
        {
            return _errorManager.ThrowBadRequest<Unit>("La presentación de mercadería indicada no existe", "ERP:MERCHANDISE_PRESENTATION_NOT_FOUND");
        }

        if (item.MerchandiseId.HasValue && item.MerchandisePresentationId.HasValue)
        {
            var presentation = await _unitOfWork.MerchandisePresentations.Entities
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == item.MerchandisePresentationId.Value, cancellationToken);

            if (presentation != null && presentation.MerchandiseId != item.MerchandiseId.Value)
            {
                return _errorManager.ThrowBadRequest<Unit>(
                    "La presentación de mercadería no pertenece a la mercadería indicada.",
                    "ERP:MERCHANDISE_PRESENTATION_MISMATCH");
            }
        }

        if (item.WarehouseId.HasValue && !await _unitOfWork.Warehouses.Entities.AsNoTracking()
            .AnyAsync(x => x.Id == item.WarehouseId.Value && x.IsActive && x.WarehouseLocation.CompanyId == request.CompanyId, cancellationToken))
        {
            return _errorManager.ThrowBadRequest<Unit>("El almacén indicado no existe o no pertenece a la compañía", "ERP:WAREHOUSE_NOT_FOUND");
        }

        if (item.EquipmentId.HasValue && !await _unitOfWork.Equipments.Entities.AsNoTracking()
            .AnyAsync(x => x.Id == item.EquipmentId.Value && x.Branch.CompanyId == request.CompanyId, cancellationToken))
        {
            return _errorManager.ThrowBadRequest<Unit>("El equipo indicado no existe o no pertenece a la compañía", "ERP:EQUIPMENT_NOT_FOUND");
        }

        foreach (var c in item.Collaborators ?? [])
        {
            if (!await _unitOfWork.Collaborators.Entities.AsNoTracking()
                .AnyAsync(x => x.Id == c.CollaboratorId && x.CompanyId == request.CompanyId, cancellationToken))
            {
                return _errorManager.ThrowBadRequest<Unit>("El colaborador indicado no existe o no pertenece a la compañía", "ERP:COLLABORATOR_NOT_FOUND");
            }
        }

        return null;
    }

    private static void ApplyMerchandiseFields(AssignmentMerchandise target, UpdateAssignmentMerchandiseCommand source)
    {
        if (source.MerchandiseId.HasValue)
            target.MerchandiseId = source.MerchandiseId;
        if (source.MerchandisePresentationId.HasValue)
            target.MerchandisePresentationId = source.MerchandisePresentationId;
        if (source.MerchandiseDescription != null)
            target.MerchandiseDescription = source.MerchandiseDescription;
        if (source.Quantity.HasValue)
            target.Quantity = source.Quantity;
        if (source.Weight.HasValue)
            target.Weight = source.Weight;
        if (source.PackageCount.HasValue)
            target.PackageCount = source.PackageCount;
        if (source.MerchandiseType.HasValue)
            target.MerchandiseType = source.MerchandiseType;
        if (source.Observations != null)
            target.Observations = source.Observations;
        if (source.WarehouseId.HasValue)
            target.WarehouseId = source.WarehouseId;

        // Equipo: asignar si viene valor; limpiar si el patch toca el recurso de equipo/maquinaria
        // (permite resolver registros mixtos/legado: quitar propio al pasar a tercerizado, y viceversa).
        var equipmentResourceTouched =
            source.EquipmentId.HasValue
            || source.HasOutsourcedMachinery
            || source.OutsourcedMachineries != null;
        if (equipmentResourceTouched)
            target.EquipmentId = source.EquipmentId;

        // Fuente de verdad: filas reales (evita flags inconsistentes). null = no tocado.
        if (source.OutsourcedCrews != null)
            target.HasOutsourcedCrew = source.OutsourcedCrews is { Count: > 0 };
        if (source.OutsourcedMachineries != null)
            target.HasOutsourcedMachinery = source.OutsourcedMachineries is { Count: > 0 };
    }

    private async System.Threading.Tasks.Task SyncCollaboratorsAsync(
        AssignmentMerchandise merchandise, UpdateAssignmentMerchandiseCommand item,
        dynamic access, UpdateAssignmentCommand request, CancellationToken cancellationToken, DateTime now)
    {
        var incoming = item.Collaborators ?? [];
        var existingById = merchandise.Collaborators.ToDictionary(c => c.Id);

        foreach (var collab in incoming)
        {
            if (collab.IsDeleted)
            {
                if (!collab.AssignmentCollaboratorId.HasValue
                    || !existingById.TryGetValue(collab.AssignmentCollaboratorId.Value, out var toDelete))
                {
                    continue;
                }
                toDelete.IsActive = false;
                toDelete.DeletedAt = now;
                continue;
            }

            if (collab.AssignmentCollaboratorId.HasValue
                && existingById.TryGetValue(collab.AssignmentCollaboratorId.Value, out var existingCollab))
            {
                existingCollab.Role = collab.Role;
                continue;
            }

            var newCollab = new AssignmentCollaborators
            {
                Id = Guid.NewGuid(),
                IsActive = true,
                Role = collab.Role,
                CreatedByUserId = access.Profile!.UserId,
                CollaboratorId = collab.CollaboratorId,
                AssignmentMerchandiseId = merchandise.Id
            };
            await _unitOfWork.AssignmentCollaborators.AssignCollaborator(newCollab);
            merchandise.Collaborators.Add(newCollab);
        }
    }
}
