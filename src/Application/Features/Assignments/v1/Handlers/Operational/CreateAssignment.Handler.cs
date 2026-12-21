using MediatR;
using AutoMapper;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Application.Commons.Interfaces;
using ERP.Core.Database.Domain.Entities.Operations;
using ERP.Core.Warehouse.Api.Application.Commons.Mappings;
using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Handlers;

public class CreateAssignmentHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager) : BaseValidatorHandler<CreateAssignmentCommand, Unit>(_unitOfWork, _errorManager)
{
    public override async Task<Unit> Handle(CreateAssignmentCommand request, CancellationToken cancellationToken)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, cancellationToken);

        if (!access.IsSuccess)
        {
            return access.ErrorResponse!;
        }

        var operationalOrder = await _unitOfWork.OperationalOrders.Entities
            .Include(operation => operation.Consignees)
            .Where(operation => operation.Id == request.OperationalOrderId
                && operation.CompanyId == request.CompanyId)
            .FirstOrDefaultAsync(cancellationToken);

        if (operationalOrder == null)
        {
            return _errorManager.ThrowNotFound<Unit>("La orden operativa no existe, o no esta en proceso de asignamiento", "ERP:NOT_FOUND_OPERATIONAL_ORDER");
        }

        Guid? consigneeId = request.OperationalOrderConsigneeId;
        var activeConsignees = operationalOrder.Consignees
            .Where(c => c.DeletedAt == null)
            .ToList();

        if (consigneeId.HasValue)
        {
            if (!activeConsignees.Any(c => c.Id == consigneeId.Value))
            {
                return _errorManager.ThrowBadRequest<Unit>(
                    "El consignatario indicado no pertenece a esta DUCA.",
                    "ERP:CONSIGNEE_NOT_IN_ORDER");
            }
        }
        else if (activeConsignees.Count == 1)
        {
            consigneeId = activeConsignees[0].Id;
        }
        else if (activeConsignees.Count > 1)
        {
            return _errorManager.ThrowBadRequest<Unit>(
                "Debe indicar el consignatario (cliente) de la asignación cuando la DUCA tiene varios clientes.",
                "ERP:ASSIGNMENT_CONSIGNEE_REQUIRED");
        }

        var assignmentOperationalEntity = new AssignmentOperational
        {
            Id = Guid.NewGuid(),
            IsActive = true,
            Status = AssignmentOperationalStatus.None,
            Observations = request.Observations,
            OperationalOrderId = request.OperationalOrderId,
            OperationalOrderConsigneeId = consigneeId,
            HasCollaboratorsAssigned = request.HasAssignedCollaborators,
            HasEquipmentAssigned = request.HasAssignedMachinery,
            AdditionalData = "{}"
        };

        await _unitOfWork.AssignmentOperationals.RegisterAssignmentOperational(assignmentOperationalEntity);

        // Crear la línea de mercadería (AssignmentMerchandise) vinculada al cliente
        var merchandiseEntity = new AssignmentMerchandise
        {
            Id = Guid.NewGuid(),
            IsActive = true,
            AssignmentOperationalId = assignmentOperationalEntity.Id,
            MerchandiseId = request.MerchandiseId,
            MerchandisePresentationId = request.MerchandisePresentationId,
            WarehouseId = request.WarehouseId,
            MerchandiseDescription = request.MerchandiseDescription,
            Quantity = request.MerchandiseQuantity,
            Weight = request.MerchandiseWeight,
            PackageCount = request.MerchandisePackageCount,
            Status = AssignmentOperationalStatus.None,
            AdditionalData = "{}",
            EquipmentId = request.AssignedMachineries.FirstOrDefault()?.MachineryId,
            HasOutsourcedCrew = request.HasOutsourcedCrew ?? false,
            HasOutsourcedMachinery = request.HasOutsourcedMachinery ?? false
        };

        await _unitOfWork.AssignmentMerchandises.RegisterAssignmentMerchandise(merchandiseEntity);
        assignmentOperationalEntity.AssignmentMerchandises.Add(merchandiseEntity);

        if (request.HasAssignedCollaborators)
        {
            foreach (var collaborator in request.AssignedCollaborators)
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

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
