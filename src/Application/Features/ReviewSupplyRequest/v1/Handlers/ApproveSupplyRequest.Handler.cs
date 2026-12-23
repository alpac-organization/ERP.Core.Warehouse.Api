using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Services;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Commons.Mappings;
using ERP.Core.Warehouse.Api.Application.Helpers.Inventory;
using ERP.Core.Warehouse.Api.Application.Features.ReviewSupplyRequest.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Features.ReviewSupplyRequest.v1.Handlers;

public class ApproveSupplyRequestHandler(
    IUnitOfWork _unitOfWork, IErrorManager _errorManager, ICodeGenerator _codeGenerator, ILogger<ApproveSupplyRequestHandler> logger)
        : BaseValidatorHandler<ApproveSupplyRequestCommand, Unit>(_unitOfWork, _errorManager)
{
    public override async Task<Unit> Handle(ApproveSupplyRequestCommand request, CancellationToken ct)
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

        var reasonExists = await _unitOfWork.ReasonsInventoryRemoval.Entities
            .AsNoTracking()
            .AnyAsync(r => r.Id == request.ReasonInventoryRemovalId && r.IsActive && r.DeletedAt == null, ct);

        if (!reasonExists)
            return _errorManager.ThrowBadRequest<Unit>(
                "El motivo de salida de inventario no es válido.", "ERP:REASON_INVENTORY_REMOVAL_NOT_FOUND");

        var outputRequest = await _unitOfWork.InventoryOutputRequests.Entities
            .FirstOrDefaultAsync(r => r.Id == request.SupplyRequestId && r.DeletedAt == null, ct);

        if (outputRequest is null)
            return _errorManager.ThrowNotFound<Unit>(
                "La solicitud de salida no fue encontrada.", "ERP:SUPPLY_REQUEST_NOT_FOUND");

        if (!string.Equals(outputRequest.Code, request.Code, StringComparison.OrdinalIgnoreCase))
            return _errorManager.ThrowBadRequest<Unit>(
                "El código no corresponde a la solicitud.", "ERP:REQUEST_CODE_MISMATCH");

        if (outputRequest.OutflowStatus != OutflowStatus.PendingReview)
            return _errorManager.ThrowBadRequest<Unit>(
                "La solicitud no está en pendiente de revisión.", "ERP:SUPPLY_REQUEST_NOT_PENDING_REVIEW");

        logger.LogInformation("📝 Aprobando solicitud de salida {Code} ({Type}).", outputRequest.Code, outputRequest.RequestType);

        var (branchCode, branchCodeError) = await SupplyRequestSharedHelper.GetBranchCodeAsync(
            _unitOfWork, _errorManager, outputRequest.BranchId, ct);

        if (branchCodeError is not null)
            return _errorManager.ThrowBadRequest<Unit>(
                "No se encontró el código de sucursal.", "ERP:BRANCH_CODE_NOT_FOUND");

        var (isSuccess, generatedCode) =
            await _codeGenerator.GenerateCodeToInventoryPendingOutPuts(branchCode!, ct);

        if (!isSuccess || string.IsNullOrWhiteSpace(generatedCode))
            return _errorManager.ThrowBadRequest<Unit>(
                "No se pudo generar el código para la salida de inventario.", "ERP:INVENTORY_OUTPUT_CODE_GENERATION_ERROR");

        try
        {
            outputRequest.OutflowStatus = OutflowStatus.Approved;
            outputRequest.ApprovedByUserChiefId = access.Profile.UserId;
            outputRequest.ApprovedAt = DateTime.UtcNow;
            await _unitOfWork.InventoryOutputRequests.UpdateAsync(outputRequest);

            var inventoryOutput = request.ToInventoryOutputEntity(outputRequest, generatedCode);
            await _unitOfWork.InventoryOutputs.RegisterInventoryOutput(inventoryOutput);

            await _unitOfWork.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            logger.LogError(ex, "Error de persistencia al aprobar la solicitud {Code}.", outputRequest.Code);
            return _errorManager.ThrowBadRequest<Unit>(
                "No se pudo aprobar la solicitud.", "ERP:SUPPLY_REQUEST_APPROVAL_PERSISTENCE_ERROR");
        }

        return Unit.Value;
    }
}
