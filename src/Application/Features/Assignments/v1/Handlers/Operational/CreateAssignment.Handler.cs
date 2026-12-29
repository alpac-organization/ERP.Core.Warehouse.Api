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
using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Dtos.Operational;

namespace ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Handlers.Operational;

public class CreateAssignmentHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager) : BaseValidatorHandler<CreateAssignmentCommand, CreateAssignmentResponseDto>(_unitOfWork, _errorManager)
{
    public override async Task<CreateAssignmentResponseDto> Handle(CreateAssignmentCommand request, CancellationToken cancellationToken)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);

        if (!access.IsSuccess)
        {
            return access.ErrorResponse!;
        }

        AssignmentCompletenessHelper.NormalizeCollections(request);

        var operationalOrder = await _unitOfWork.OperationalOrders.Entities
            .Include(operation => operation.Consignees)
            .Where(operation => operation.Id == request.OperationalOrderId
                && operation.CompanyId == request.CompanyId)
            .FirstOrDefaultAsync(cancellationToken);

        if (operationalOrder == null)
        {
            return _errorManager.ThrowNotFound<CreateAssignmentResponseDto>("La orden operativa no existe", "ERP:NOT_FOUND_OPERATIONAL_ORDER");
        }

        if (operationalOrder.DeletedAt != null)
        {
            return _errorManager.ThrowBadRequest<CreateAssignmentResponseDto>("La orden operativa no esta activa para asignacion", "ERP:OPERATIONAL_ORDER_NOT_AVAILABLE");
        }

        var isOperationalOrderInfoComplete = AssignmentCompletenessHelper.IsOperationalOrderInfoComplete(operationalOrder);

        var activeConsignees = operationalOrder.Consignees
            .Where(c => c.DeletedAt == null)
            .ToList();

        var customer = await _unitOfWork.Customers.Entities
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == request.CustomerId
                && c.CompanyId == request.CompanyId
                && c.IsActive
                && c.DeletedAt == null, cancellationToken);

        if (customer == null)
        {
            return _errorManager.ThrowNotFound<CreateAssignmentResponseDto>("El cliente indicado no existe", "ERP:CUSTOMER_NOT_FOUND");
        }

        var consignee = activeConsignees.FirstOrDefault(c => c.CustomerId == request.CustomerId);
        if (consignee == null)
        {
            consignee = new OperationalOrderConsignee
            {
                Id = Guid.NewGuid(),
                OperationalOrderId = operationalOrder.Id,
                CustomerId = request.CustomerId
            };

            await _unitOfWork.OperationalOrderConsignees.RegisterConsignee(consignee);
            operationalOrder.Consignees.Add(consignee);
            activeConsignees.Add(consignee);
        }

        var consigneeId = consignee.Id;

        var hasActiveAssignment = await _unitOfWork.AssignmentOperationals.Entities
            .AsNoTracking()
            .AnyAsync(a => a.OperationalOrderId == request.OperationalOrderId
                && a.OperationalOrderConsigneeId == consigneeId
                && a.IsActive
                && a.DeletedAt == null, cancellationToken);

        if (hasActiveAssignment)
        {
            return _errorManager.ThrowBadRequest<CreateAssignmentResponseDto>(
                "Ya existe una asignación activa para este consignatario en la orden operativa.",
                "ERP:ASSIGNMENT_ALREADY_EXISTS");
        }

        // Validar referencias de mercaderías
        foreach (var m in request.Merchandises)
        {
            if (m.MerchandiseId.HasValue && !await _unitOfWork.Merchandises.Entities.AsNoTracking().AnyAsync(x => x.Id == m.MerchandiseId.Value, cancellationToken))
            {
                return _errorManager.ThrowBadRequest<CreateAssignmentResponseDto>("La mercadería indicada no existe", "ERP:MERCHANDISE_NOT_FOUND");
            }

            if (m.MerchandisePresentationId.HasValue && !await _unitOfWork.MerchandisePresentations.Entities.AsNoTracking().AnyAsync(x => x.Id == m.MerchandisePresentationId.Value, cancellationToken))
            {
                return _errorManager.ThrowBadRequest<CreateAssignmentResponseDto>("La presentación de mercadería indicada no existe", "ERP:MERCHANDISE_PRESENTATION_NOT_FOUND");
            }

            if (m.MerchandiseId.HasValue && m.MerchandisePresentationId.HasValue)
            {
                var presentation = await _unitOfWork.MerchandisePresentations.Entities
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => x.Id == m.MerchandisePresentationId.Value, cancellationToken);

                if (presentation != null && presentation.MerchandiseId != m.MerchandiseId.Value)
                {
                    return _errorManager.ThrowBadRequest<CreateAssignmentResponseDto>(
                        "La presentación de mercadería no pertenece a la mercadería indicada.",
                        "ERP:MERCHANDISE_PRESENTATION_MISMATCH");
                }
            }

            if (m.WarehouseId.HasValue && !await _unitOfWork.Warehouses.Entities.AsNoTracking().AnyAsync(x => x.Id == m.WarehouseId.Value && x.IsActive && x.WarehouseLocation.CompanyId == request.CompanyId, cancellationToken))
            {
                return _errorManager.ThrowBadRequest<CreateAssignmentResponseDto>("El almacén indicado no existe o no pertenece a la compañía", "ERP:WAREHOUSE_NOT_FOUND");
            }

            if (m.EquipmentId.HasValue && !await _unitOfWork.Equipments.Entities.AsNoTracking().AnyAsync(x => x.Id == m.EquipmentId.Value && x.Branch.CompanyId == request.CompanyId, cancellationToken))
            {
                return _errorManager.ThrowBadRequest<CreateAssignmentResponseDto>("El equipo indicado no existe o no pertenece a la compañía", "ERP:EQUIPMENT_NOT_FOUND");
            }

            foreach (var c in m.Collaborators)
            {
                if (!await _unitOfWork.Collaborators.Entities.AsNoTracking().AnyAsync(x => x.Id == c.CollaboratorId && x.CompanyId == request.CompanyId, cancellationToken))
                {
                    return _errorManager.ThrowBadRequest<CreateAssignmentResponseDto>("El colaborador indicado no existe o no pertenece a la compañía", "ERP:COLLABORATOR_NOT_FOUND");
                }
            }
        }

        var assignmentOperationalEntity = request.ToAssignmentOperationalEntity(consigneeId, isOperationalOrderInfoComplete);

        await _unitOfWork.AssignmentOperationals.RegisterAssignmentOperational(assignmentOperationalEntity);

        foreach (var m in request.Merchandises)
        {
            var merchandiseEntity = m.ToAssignmentMerchandiseEntity(assignmentOperationalEntity.Id, isOperationalOrderInfoComplete);

            await _unitOfWork.AssignmentMerchandises.RegisterAssignmentMerchandise(merchandiseEntity);
            assignmentOperationalEntity.AssignmentMerchandises.Add(merchandiseEntity);

            foreach (var collaborator in m.Collaborators)
            {
                var assignmentCollaborator = new AssignmentCollaborators
                {
                    Id = Guid.NewGuid(),
                    IsActive = true,
                    Role = collaborator.Role,
                    CreatedByUserId = access.Profile.UserId,
                    CollaboratorId = collaborator.CollaboratorId,
                    AssignmentMerchandiseId = merchandiseEntity.Id
                };
                await _unitOfWork.AssignmentCollaborators.AssignCollaborator(assignmentCollaborator);
                merchandiseEntity.Collaborators.Add(assignmentCollaborator);
            }
        }

        operationalOrder.HasAssignmentOperationalActive = true;
        if (isOperationalOrderInfoComplete && operationalOrder.Status == OperationalOrderStatus.PendingDocument)
        {
            operationalOrder.Status = OperationalOrderStatus.Assignment;
        }
        await _unitOfWork.OperationalOrders.UpdateAsync(operationalOrder);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new CreateAssignmentResponseDto
        {
            AssignmentId = assignmentOperationalEntity.Id,
            OperationalOrderId = operationalOrder.Id
        };
    }
}