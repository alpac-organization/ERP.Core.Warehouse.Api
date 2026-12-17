using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Inventory;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.InventoryAdjustments.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.InventoryAdjustments.v1.Queries;

namespace ERP.Core.Warehouse.Api.Application.Features.InventoryAdjustments.v1.Handlers
{
    public class GetInventoryAdjustmentRequestsHandler(
        IUnitOfWork unitOfWork,
        IErrorManager errorManager)
        : BaseValidatorHandler<GetInventoryAdjustmentRequestsQuery, PagedResponse<InventoryAdjustmentRequestDto>>(unitOfWork, errorManager)
    {
        public override async Task<PagedResponse<InventoryAdjustmentRequestDto>> Handle(
            GetInventoryAdjustmentRequestsQuery request,
            CancellationToken ct)
        {
            var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, ct);
            if (!access.IsSuccess)
                return access.ErrorResponse!;

            var roleType = access.Role?.RoleType;
            var isAdministrator = roleType == RoleType.Administrator;
            var isManager = roleType == RoleType.Manager;

            var query = _unitOfWork.InventoryAdjustmentRequests.Entities
                .AsNoTracking()
                .Where(adj => adj.DeletedAt == null && adj.CompanyId == request.CompanyId);

            if (!isAdministrator)
            {
                query = query.Where(adj => adj.BranchId == access.Profile.BranchId);
            }
            else if (request.BranchId.HasValue)
            {
                query = query.Where(adj => adj.BranchId == request.BranchId.Value);
            }

            if (!isAdministrator && !isManager)
            {
                query = query.Where(adj => adj.WorkAreaId == access.Profile.AreaId);
            }

            if (request.PhysicalCountId.HasValue)
                query = query.Where(adj => adj.PhysicalCountId == request.PhysicalCountId.Value);

            if (request.Status.HasValue)
                query = query.Where(adj => adj.Status == request.Status.Value);

            if (request.Reason.HasValue)
                query = query.Where(adj => adj.Reason == request.Reason.Value);

            if (request.DeductibleType.HasValue)
                query = query.Where(adj => adj.DeductibleType == request.DeductibleType.Value);

            if (request.IsSurplus.HasValue)
                query = query.Where(adj => adj.IsSurplus == request.IsSurplus.Value);

            if (request.CountType.HasValue)
                query = query.Where(adj => adj.PhysicalCount.CountType == request.CountType.Value);

            if (!string.IsNullOrWhiteSpace(request.Code))
            {
                var normalized = request.Code.Trim().ToLower();
                query = query.Where(adj =>
                    adj.Code.ToLower().Contains(normalized) ||
                    (adj.Product.Code != null && adj.Product.Code.ToLower().Contains(normalized)) ||
                    (adj.Product.ProductName != null && adj.Product.ProductName.ToLower().Contains(normalized)));
            }

            var pageNumber = request.PageNumber < 1 ? 1 : request.PageNumber;
            var pageSize = request.PageSize < 1 ? 10 : request.PageSize;

            var total = await query.CountAsync(ct);

            var records = await query
                .Include(adj => adj.PhysicalCount)
                .Include(adj => adj.Branch)
                .Include(adj => adj.WorkArea)
                .Include(adj => adj.CostCenter)
                .Include(adj => adj.Product)
                    .ThenInclude(p => p.UnitMeasure)
                .Include(adj => adj.Collaborator)
                .Include(adj => adj.RequestedByUser)
                .Include(adj => adj.ReviewedByUser)
                .Include(adj => adj.InventoryEntry)
                .Include(adj => adj.InventoryOutput)
                .AsSplitQuery()
                .OrderByDescending(adj => adj.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(ct);

            var data = records.Select(InventoryAdjustmentMapper.ToDto).ToList();

            return new PagedResponse<InventoryAdjustmentRequestDto>(data, pageNumber, pageSize, total);
        }
    }

    public class GetInventoryAdjustmentRequestDetailsHandler(
        IUnitOfWork unitOfWork,
        IErrorManager errorManager)
        : BaseValidatorHandler<GetInventoryAdjustmentRequestDetailsQuery, InventoryAdjustmentRequestDto>(unitOfWork, errorManager)
    {
        public override async Task<InventoryAdjustmentRequestDto> Handle(
            GetInventoryAdjustmentRequestDetailsQuery request,
            CancellationToken ct)
        {
            var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode!, ct);
            if (!access.IsSuccess)
                return access.ErrorResponse!;

            var roleType = access.Role?.RoleType;
            if (roleType is not (RoleType.Administrator or RoleType.Manager))
            {
                return _errorManager.ThrowForbidden<InventoryAdjustmentRequestDto>(
                    "Solo administradores y managers pueden consultar el detalle de ajustes de inventario.",
                    "ERP:FORBIDDEN");
            }

            var query = _unitOfWork.InventoryAdjustmentRequests.Entities
                .AsNoTracking()
                .Include(adj => adj.PhysicalCount)
                .Include(adj => adj.Branch)
                .Include(adj => adj.WorkArea)
                .Include(adj => adj.CostCenter)
                .Include(adj => adj.Product)
                    .ThenInclude(p => p.UnitMeasure)
                .Include(adj => adj.Collaborator)
                .Include(adj => adj.RequestedByUser)
                .Include(adj => adj.ReviewedByUser)
                .Include(adj => adj.InventoryEntry)
                .Include(adj => adj.InventoryOutput)
                .AsSplitQuery()
                .Where(adj =>
                    adj.Id == request.AdjustmentRequestId &&
                    adj.CompanyId == request.CompanyId &&
                    adj.DeletedAt == null);

            if (roleType == RoleType.Manager)
            {
                query = query.Where(adj => adj.BranchId == access.Profile.BranchId);
            }

            var record = await query.FirstOrDefaultAsync(ct);
            if (record is null)
            {
                return _errorManager.ThrowNotFound<InventoryAdjustmentRequestDto>(
                    "Solicitud de ajuste de inventario no encontrada.",
                    "ERP:ADJUSTMENT_REQUEST_NOT_FOUND");
            }

            return InventoryAdjustmentMapper.ToDto(record);
        }
    }

    internal static class InventoryAdjustmentMapper
    {
        public static InventoryAdjustmentRequestDto ToDto(InventoryAdjustmentRequest adj) => new()
        {
            InventoryAdjustmentRequestId = adj.Id,
            Code = adj.Code,
            PhysicalCountId = adj.PhysicalCountId,
            PhysicalCountLineId = adj.PhysicalCountLineId,
            CountType = adj.PhysicalCount?.CountType ?? PhysicalCountType.Routine,
            BranchId = adj.BranchId,
            BranchName = adj.Branch?.BranchName,
            WorkAreaId = adj.WorkAreaId,
            WorkAreaName = adj.WorkArea?.WorkAreaName,
            CostCenterId = adj.CostCenterId,
            CostCenterName = adj.CostCenter?.CostCenterName,
            ProductId = adj.ProductId,
            ProductCode = adj.Product?.Code,
            ProductName = adj.Product?.ProductName,
            UnitMeasure = adj.Product?.UnitMeasure?.Name ?? adj.Product?.UnitMeasure?.Symbol,
            SystemQuantity = adj.SystemQuantity,
            PhysicalQuantity = adj.PhysicalQuantity,
            AdjustmentQuantity = adj.AdjustmentQuantity,
            IsSurplus = adj.IsSurplus,
            UnitCost = adj.UnitCost,
            TotalCost = adj.TotalCost,
            Reason = adj.Reason,
            DeductibleType = adj.DeductibleType,
            Status = adj.Status,
            Justification = adj.Justification,
            CollaboratorId = adj.CollaboratorId,
            CollaboratorName = adj.Collaborator is not null
                ? $"{adj.Collaborator.FirstName} {adj.Collaborator.FirstLastname}".Trim()
                : null,
            CollaboratorIdentification = adj.Collaborator?.IdentificationNumber,
            CollaboratorPictureUrl = adj.Collaborator?.PictureUrl,
            ChargeJustification = adj.ChargeJustification,
            ApplyPayrollDeduction = adj.ApplyPayrollDeduction,
            NumberFortnights = adj.NumberFortnights,
            DeductionAmount = adj.DeductionAmount,
            DeductionId = adj.DeductionId,
            RequestedByName = adj.RequestedByUser?.Fullname ?? adj.RequestedByUser?.UserName ?? adj.RequestedByUser?.Email,
            RequestedByPictureUrl = adj.RequestedByUser?.PictureUrl,
            CreatedAt = adj.CreatedAt,
            ReviewedByName = adj.ReviewedByUser?.Fullname ?? adj.ReviewedByUser?.UserName ?? adj.ReviewedByUser?.Email,
            ReviewedByPictureUrl = adj.ReviewedByUser?.PictureUrl,
            ReviewedAt = adj.ReviewedAt,
            ReviewComments = adj.ReviewComments,
            InventoryEntryId = adj.InventoryEntryId,
            InventoryEntryCode = adj.InventoryEntry?.Code,
            InventoryOutputId = adj.InventoryOutputId,
            InventoryOutputCode = adj.InventoryOutput?.Code,
            KardexId = adj.KardexId
        };
    }
}
