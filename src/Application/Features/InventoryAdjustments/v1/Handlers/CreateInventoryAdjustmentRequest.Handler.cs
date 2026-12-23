using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Inventory;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Features.InventoryAdjustments.v1.Commands;
using ERP.Core.Warehouse.Api.Application.Features.InventoryAdjustments.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.InventoryAdjustments.v1.Handlers
{
    public class CreateInventoryAdjustmentRequestHandler(
        IUnitOfWork unitOfWork,
        IErrorManager errorManager)
        : BaseValidatorHandler<CreateInventoryAdjustmentRequestCommand, CreateInventoryAdjustmentRequestResponse>(unitOfWork, errorManager)
    {
        public override async Task<CreateInventoryAdjustmentRequestResponse> Handle(
            CreateInventoryAdjustmentRequestCommand request,
            CancellationToken ct)
        {
            var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, ct);
            if (!access.IsSuccess)
                return access.ErrorResponse!;

            if (access.Role?.RoleType is not (RoleType.Administrator or RoleType.Manager))
            {
                return _errorManager.ThrowForbidden<CreateInventoryAdjustmentRequestResponse>(
                    "Solo administradores y managers pueden crear solicitudes de ajuste de inventario.",
                    "ERP:FORBIDDEN");
            }

            var line = await _unitOfWork.PhysicalCountLines.Entities
                .Include(l => l.PhysicalCount)
                    .ThenInclude(pc => pc.Branch)
                .Include(l => l.ProductStock)
                    .ThenInclude(ps => ps.Product)
                .Include(l => l.ProductStock)
                    .ThenInclude(ps => ps.CostCenter)
                .Include(l => l.ProductStock)
                    .ThenInclude(ps => ps.UnitMeasure)
                .Where(l =>
                    l.Id == request.PhysicalCountLineId &&
                    l.PhysicalCountId == request.PhysicalCountId &&
                    l.DeletedAt == null &&
                    l.PhysicalCount.CompanyId == request.CompanyId &&
                    l.PhysicalCount.DeletedAt == null)
                .FirstOrDefaultAsync(ct);

            if (line is null)
            {
                return _errorManager.ThrowNotFound<CreateInventoryAdjustmentRequestResponse>(
                    "Línea de levantamiento físico no encontrada.",
                    "ERP:PHYSICAL_COUNT_LINE_NOT_FOUND");
            }

            if (access.Role.RoleType == RoleType.Manager && line.PhysicalCount.BranchId != access.Profile.BranchId)
            {
                return _errorManager.ThrowUnauthorized<CreateInventoryAdjustmentRequestResponse>(
                    "No tiene acceso a levantamientos físicos de otra sucursal.",
                    "ERP:INVALID_BRANCH_ACCESS");
            }

            if (!line.PhysicalStock.HasValue || !line.Difference.HasValue)
            {
                return _errorManager.ThrowBadRequest<CreateInventoryAdjustmentRequestResponse>(
                    "La línea aún no tiene conteo físico registrado.",
                    "ERP:PHYSICAL_COUNT_LINE_NOT_COUNTED");
            }

            var difference = Math.Round(line.Difference.Value, 3, MidpointRounding.AwayFromZero);
            if (difference == 0m)
            {
                return _errorManager.ThrowBadRequest<CreateInventoryAdjustmentRequestResponse>(
                    "La línea no presenta diferencia entre el stock del sistema y el stock físico.",
                    "ERP:NO_STOCK_DIFFERENCE");
            }

            var isSurplus = difference > 0m;
            var requiresDeductible = request.Reason is InventoryAdjustmentReason.Damage or InventoryAdjustmentReason.HandlingDispatch;
            var isCollaboratorDeductible =
                requiresDeductible &&
                request.DeductibleType == InventoryAdjustmentDeductibleType.Collaborator;

            var hasActiveRequest = await _unitOfWork.InventoryAdjustmentRequests.Entities
                .AsNoTracking()
                .Where(adj =>
                    adj.PhysicalCountLineId == line.Id &&
                    adj.DeletedAt == null &&
                    (adj.Status == InventoryAdjustmentStatus.PendingReview ||
                     adj.Status == InventoryAdjustmentStatus.Approved))
                .AnyAsync(ct);

            if (hasActiveRequest)
            {
                return _errorManager.ThrowBadRequest<CreateInventoryAdjustmentRequestResponse>(
                    "Esta línea ya cuenta con una solicitud de ajuste pendiente o aprobada.",
                    "ERP:ADJUSTMENT_REQUEST_EXISTS");
            }

            if (isCollaboratorDeductible)
            {
                return _errorManager.ThrowBadRequest<CreateInventoryAdjustmentRequestResponse>(
                    "El deducible a colaborador se encuentra deshabilitado temporalmente.",
                    "ERP:COLLABORATOR_DEDUCTIBLE_DISABLED");
            }

            if (isCollaboratorDeductible)
            {
                var collaboratorExists = await _unitOfWork.Collaborators.Entities
                    .AsNoTracking()
                    .Where(c =>
                        c.Id == request.CollaboratorId &&
                        c.CompanyId == request.CompanyId &&
                        c.DeletedAt == null &&
                        c.Status != CollaboratorStatus.Inactive &&
                        c.Status != CollaboratorStatus.Terminated)
                    .AnyAsync(ct);

                if (!collaboratorExists)
                {
                    return _errorManager.ThrowBadRequest<CreateInventoryAdjustmentRequestResponse>(
                        "El colaborador seleccionado no existe o no está activo.",
                        "ERP:COLLABORATOR_NOT_FOUND");
                }
            }

            var adjustmentQuantity = Math.Abs(difference);

            var latestKardex = await _unitOfWork.Kardex.Entities
                .AsNoTracking()
                .Where(k =>
                    k.DeletedAt == null &&
                    k.ProductId == line.ProductStock.ProductId &&
                    k.CostCenterId == line.ProductStock.CostCenterId)
                .OrderByDescending(k => k.CreatedAt)
                .ThenByDescending(k => k.TransactionDate)
                .ThenByDescending(k => k.TransactionTime)
                .Select(k => new { k.AverageCost, k.UnitCost })
                .FirstOrDefaultAsync(ct);

            var resolvedCost = latestKardex is { AverageCost: > 0m }
                ? latestKardex.AverageCost
                : latestKardex is { UnitCost: > 0m }
                    ? latestKardex.UnitCost
                    : line.ProductStock.WeightedAverageCost;

            var unitCost = Math.Round(resolvedCost, 2, MidpointRounding.AwayFromZero);
            var totalCost = Math.Round(adjustmentQuantity * unitCost, 2, MidpointRounding.AwayFromZero);

            var branchCode = (line.PhysicalCount.Branch?.BranchCode ?? "GEN").Trim().ToUpperInvariant();
            var existingCount = await _unitOfWork.InventoryAdjustmentRequests.Entities
                .AsNoTracking()
                .Where(adj => adj.CompanyId == request.CompanyId && adj.BranchId == line.PhysicalCount.BranchId)
                .CountAsync(ct);

            var code = $"AJ-{branchCode}-{(existingCount + 1):D4}";

            var workAreaId = line.ProductStock.CostCenter?.WorkAreaId ?? access.Profile.AreaId;

            var entity = new InventoryAdjustmentRequest
            {
                Id = Guid.NewGuid(),
                Code = code,
                CompanyId = request.CompanyId,
                BranchId = line.PhysicalCount.BranchId,
                WorkAreaId = workAreaId,
                CostCenterId = line.ProductStock.CostCenterId,
                PhysicalCountId = line.PhysicalCountId,
                PhysicalCountLineId = line.Id,
                ProductStockId = line.ProductStockId,
                ProductId = line.ProductStock.ProductId,
                SystemQuantity = Math.Round(line.SystemStock, 3, MidpointRounding.AwayFromZero),
                PhysicalQuantity = Math.Round(line.PhysicalStock.Value, 3, MidpointRounding.AwayFromZero),
                AdjustmentQuantity = adjustmentQuantity,
                IsSurplus = isSurplus,
                UnitCost = unitCost,
                TotalCost = totalCost,
                Reason = request.Reason,
                DeductibleType = requiresDeductible ? request.DeductibleType : null,
                Status = InventoryAdjustmentStatus.PendingReview,
                Justification = request.Justification.Trim(),
                CollaboratorId = isCollaboratorDeductible ? request.CollaboratorId : null,
                ChargeJustification = isCollaboratorDeductible ? request.ChargeJustification?.Trim() : null,
                ApplyPayrollDeduction = isCollaboratorDeductible,
                NumberFortnights = isCollaboratorDeductible ? 1 : null,
                DeductionAmount = isCollaboratorDeductible ? totalCost : null,
                RequestedByUserId = request.UserId
            };

            await _unitOfWork.InventoryAdjustmentRequests.RegisterAdjustmentRequest(entity);
            await _unitOfWork.SaveChangesAsync(ct);

            return new CreateInventoryAdjustmentRequestResponse
            {
                InventoryAdjustmentRequestId = entity.Id,
                Code = entity.Code
            };
        }
    }
}
