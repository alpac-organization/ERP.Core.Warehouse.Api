using MediatR;
using AutoMapper;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Application.Commons.Interfaces;
using ERP.Core.Warehouse.Api.Application.Commons.Mappings;
using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Handlers.Operational
{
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
                // Flujo actual: 1 DUCA = 1 cliente, se asocia automáticamente.
                consigneeId = activeConsignees[0].Id;
            }
            else if (activeConsignees.Count > 1)
            {
                return _errorManager.ThrowBadRequest<Unit>(
                    "Debe indicar el consignatario (cliente) de la asignación cuando la DUCA tiene varios clientes.",
                    "ERP:ASSIGNMENT_CONSIGNEE_REQUIRED");
            }

            var assignmentOperationalEntity = AssignmentMapper.ToAssignmentOperationalEntity(request);
            assignmentOperationalEntity.OperationalOrderConsigneeId = consigneeId;
            
            await _unitOfWork.AssignmentOperationals.RegisterAssignmentOperational(assignmentOperationalEntity);

            if (request.HasAssignedCollaborators)
            {
                var forkliftCount = request.AssignedCollaborators.Count(c => c.Role == AssignmentCollaboratorsRoles.ForkliftOperator);
                if (forkliftCount > 1)
                {
                    return _errorManager.ThrowBadRequest<Unit>(
                        "Solo se permite un operador de montacargas por asignación.",
                        "ERP:FORKLIFT_OPERATOR_SINGLE_ALLOWED");
                }

                assignmentOperationalEntity.HasCollaboratorsAssigned = true;

                //Insert de colaboradores y destipulaciones de roles

                foreach (var collaborator in request.AssignedCollaborators)
                {
                    var assignmentCollaborator = AssignmentMapper.ToAssignmentCollaboratorsEntity(collaborator, assignmentOperationalEntity.Id, access.Profile.UserId);
                    await _unitOfWork.AssignmentCollaborators.AssignCollaborator(assignmentCollaborator);
                }
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return Unit.Value;
        }
    }
}