using MediatR;
using Microsoft.EntityFrameworkCore;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Application.Commons.Interfaces;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;
using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Commands;
using ERP.Core.Warehouse.Api.Application.Helpers.Assignments;
using System.Text.Json;

namespace ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Handlers;

public class FinishTaskHandler(IUnitOfWork _unitOfWork, IErrorManager _errorManager)
    : BaseValidatorHandler<FinishTaskCommand, Unit>(_unitOfWork, _errorManager)
{
    public override async Task<Unit> Handle(FinishTaskCommand request, CancellationToken ct)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode, ct);
        if (!access.IsSuccess) return access.ErrorResponse!;

        var assignment = await _unitOfWork.AssignmentOperationals.Entities
            .Where(a => a.Id == request.AssignmentId && a.OperationalOrderId == request.OperationalOrderId)
            .Where(a => a.IsActive && a.DeletedAt == null)
            .Include(a => a.AssignmentMerchandises)
                .ThenInclude(m => m.StockPlacements)
                    .ThenInclude(p => p.LotPosition)
            .Include(a => a.AssignmentMerchandises)
                .ThenInclude(m => m.StockPlacements)
                    .ThenInclude(p => p.RackPosition)
            .Include(a => a.OperationalOrder)
            .FirstOrDefaultAsync(ct);

        if (assignment is null)
            return _errorManager.ThrowNotFound<Unit>("No se encontró la asignación solicitada.",
                "ERP:ASSIGNMENT_NOT_FOUND");

        var merchandise = assignment.AssignmentMerchandises.FirstOrDefault();
        if (merchandise is null)
            return _errorManager.ThrowNotFound<Unit>("No se encontró la mercadería de la asignación.",
                "ERP:ASSIGNMENT_MERCHANDISE_NOT_FOUND");

        if (merchandise.Status == AssignmentOperationalStatus.Downloaded)
            return _errorManager.ThrowBadRequest<Unit>("La operación ya fue finalizada.",
                "ERP:ASSIGNMENT_DOWNLOADED");

        if (merchandise.Status != AssignmentOperationalStatus.InProgress)
            return _errorManager.ThrowBadRequest<Unit>("La asignación no está en proceso.",
                "ERP:ASSIGNMENT_NOT_IN_PROGRESS");

        var positioning = DeserializeAdditionalData(merchandise.AdditionalData);
        if (positioning.PositionatingInformation.Count == 0)
            return _errorManager.ThrowBadRequest<Unit>(
                "Debe registrar la información de polines antes de finalizar la tarea.",
                "ERP:ASSIGNMENT_NO_POSITIONING_INFORMATION");

        var stockPlacements = merchandise.StockPlacements.ToList();

        if (stockPlacements.Count == 0)
            return _errorManager.ThrowBadRequest<Unit>(
                "Debe asignar al menos una posición de almacén antes de finalizar la tarea.",
                "ERP:ASSIGNMENT_NO_POSITIONS");

        foreach (var stockPlacement in stockPlacements)
        {
            if (stockPlacement.LotPosition?.Status == RackStatus.Reserved)
            {
                stockPlacement.LotPosition.Status = RackStatus.Occupied;
                await _unitOfWork.LotsPositions.UpdateAsync(stockPlacement.LotPosition);
            }

            if (stockPlacement.RackPosition?.Status == RackStatus.Reserved)
            {
                stockPlacement.RackPosition.Status = RackStatus.Occupied;
                await _unitOfWork.RackPositions.UpdateAsync(stockPlacement.RackPosition);
            }
        }

        merchandise.Status = AssignmentOperationalStatus.Downloaded;
        await _unitOfWork.AssignmentMerchandises.UpdateAsync(merchandise);

        // Si todas las mercaderías de esta asignación están descargadas, marcar la asignación
        var hasNonDownloadedMerch = assignment.AssignmentMerchandises
            .Any(m => m.Id != merchandise.Id && m.IsActive && m.DeletedAt == null
                && m.Status != AssignmentOperationalStatus.Downloaded);
        if (!hasNonDownloadedMerch)
        {
            assignment.Status = AssignmentOperationalStatus.Downloaded;
            await _unitOfWork.AssignmentOperationals.UpdateAsync(assignment);
        }

        // Si no quedan asignaciones activas sin descargar, completar la OP
        var hasNonDownloadedAssignments = await _unitOfWork.AssignmentOperationals.Entities
            .AnyAsync(a => a.OperationalOrderId == request.OperationalOrderId
                && a.Id != assignment.Id
                && a.IsActive
                && a.DeletedAt == null
                && a.Status != AssignmentOperationalStatus.Downloaded, ct);

        if (!hasNonDownloadedAssignments)
        {
            // también verificar las mercaderías de esta misma asignación
            var thisAssignmentAllDownloaded = assignment.AssignmentMerchandises
                .All(m => !m.IsActive || m.DeletedAt != null || m.Status == AssignmentOperationalStatus.Downloaded);
            if (thisAssignmentAllDownloaded)
            {
                assignment.OperationalOrder.Status = OperationalOrderStatus.Completed;
                await _unitOfWork.OperationalOrders.UpdateAsync(assignment.OperationalOrder);
            }
        }

        await _unitOfWork.SaveChangesAsync(ct);

        return Unit.Value;
    }

    private static AdditionalDataAssingmentOperational DeserializeAdditionalData(string? additionalDataJson)
    {
        if (string.IsNullOrWhiteSpace(additionalDataJson))
            return new AdditionalDataAssingmentOperational();
        var data = JsonSerializer.Deserialize<AdditionalDataAssingmentOperational>(additionalDataJson, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower })
            ?? new AdditionalDataAssingmentOperational();
        data.PositionatingInformation ??= [];
        return data;
    }
}

public class AdditionalDataAssingmentOperational
{
    public List<ERP.Core.Database.Domain.Entities.Operations.PositionatingInformation> PositionatingInformation { get; set; } = [];
}
