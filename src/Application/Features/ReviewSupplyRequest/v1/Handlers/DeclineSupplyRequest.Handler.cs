using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Helpers.Inventory;
using ERP.Core.Warehouse.Api.Application.Features.ReviewSupplyRequest.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.ReviewSupplyRequest.v1.Handlers;

public class DeclineSupplyRequestHandler(
    IUnitOfWork _unitOfWork, IErrorManager _errorManager, ILogger<DeclineSupplyRequestHandler> logger)
    : BaseValidatorHandler<DeclineSupplyRequestCommand, Unit>(_unitOfWork, _errorManager)
{
    public override async Task<Unit> Handle(DeclineSupplyRequestCommand request, CancellationToken ct)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode, ct);
        if (!access.IsSuccess) return access.ErrorResponse!;

        var areaError = await SupplyRequestSharedHelper.ValidateInventoryAreaAsync(
            _unitOfWork, _errorManager, access.Profile.AreaId, ct);

        if (areaError is not null)
            return _errorManager.ThrowBadRequest<Unit>("No tienes permiso para esta acción", "ERP:USER_NOT_AUTOIZED");

        if (access.Role?.RoleType is not (RoleType.Supervisor or RoleType.Administrator))
            return _errorManager.ThrowBadRequest<Unit>(
                "No tienes permiso para esta acción.", "ERP:USER_NOT_AUTOIZED");

        var outputRequest = await _unitOfWork.InventoryOutputRequests.Entities
            .Include(r => r.Items)
            .FirstOrDefaultAsync(r => r.Id == request.SupplyRequestId && r.DeletedAt == null, ct);

        if (outputRequest is null)
            return _errorManager.ThrowNotFound<Unit>("La solicitud no fue encontrada.", "ERP:REQUEST_NOT_FOUND");

        if (!string.Equals(outputRequest.Code, request.Code, StringComparison.OrdinalIgnoreCase))
            return _errorManager.ThrowBadRequest<Unit>(
                "El código no corresponde a la solicitud.", "ERP:REQUEST_CODE_MISMATCH");

        if (outputRequest.OutflowStatus != OutflowStatus.PendingReview)
            return _errorManager.ThrowBadRequest<Unit>(
                "La solicitud no está en pendiente de revisión.", "ERP:REQUEST_NOT_PENDING_REVIEW");

        logger.LogInformation("📝 Rechazando solicitud de salida {Code} ({Type}).", outputRequest.Code, outputRequest.RequestType);

        var revertedByStock = outputRequest.Items
            .Where(i => i.IsActive && i.DeletedAt == null)
            .GroupBy(i => i.ProductStockId)
            .ToDictionary(g => g.Key, g => g.Sum(i => i.RequestedQuantity));

        await StockReservationHelper.RevertStockAsync(_unitOfWork, revertedByStock, ct);

        try
        {
            outputRequest.OutflowStatus = OutflowStatus.Annuled;
            outputRequest.AnnulledByUserChiefId = access.Profile.UserId;
            await _unitOfWork.InventoryOutputRequests.UpdateAsync(outputRequest);
            await _unitOfWork.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            logger.LogError(ex, "Error de persistencia al rechazar la solicitud {Code}.", outputRequest.Code);
            return _errorManager.ThrowBadRequest<Unit>(
                "No se pudo rechazar la solicitud.", "ERP:SUPPLY_REQUEST_DECLINE_PERSISTENCE_ERROR");
        }

        return Unit.Value;
    }
}
