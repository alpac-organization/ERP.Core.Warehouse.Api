using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Helpers.Inventory;
using ERP.Core.Warehouse.Api.Application.Features.InventoryOutputRequests.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.InventoryOutputRequests.v1.Queries;

namespace ERP.Core.Warehouse.Api.Application.Features.InventoryOutputRequests.v1.Handlers;

public class GetInventoryOutputRequestsHandler(IUnitOfWork unitOfWork, IErrorManager errorManager)
    : BaseValidatorHandler<GetInventoryOutputRequestsQuery, PagedResponse<GetInventoryOutputRequestDto>>(unitOfWork, errorManager)
{
    public override async Task<PagedResponse<GetInventoryOutputRequestDto>> Handle(
        GetInventoryOutputRequestsQuery request,
        CancellationToken ct)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode, ct);
        if (!access.IsSuccess) return access.ErrorResponse!;

        if (access.Role?.RoleType is not (RoleType.Administrator or RoleType.Manager or RoleType.Supervisor or RoleType.Operator))
            return _errorManager.ThrowUnauthorized<PagedResponse<GetInventoryOutputRequestDto>>(
                "No tienes acceso a realizar esta acción", "ERP:INVALID_ACCESS");

        var branchId = access.Profile.BranchId;
        var isAdministrator = access.Role?.RoleType == RoleType.Administrator;

        var query = _unitOfWork.InventoryOutputRequests.Entities
            .ApplyBaseSupplyRequestFilter(branchId, request.Code, request.Status, isAdministrator, request.CompanyId)
            .ApplyRequestAccessFilter(access)
            .AsNoTracking();

        if (request.RequestType.HasValue)
            query = query.Where(r => r.RequestType == request.RequestType.Value);

        if (request.ReasonUse.HasValue)
            query = query.Where(r => r.ReasonUse == request.ReasonUse.Value);

        if (request.EquipmentId.HasValue)
            query = query.Where(r => r.Items.Any(i => i.EquipmentId == request.EquipmentId.Value));

        if (request.ProductStockId.HasValue)
            query = query.Where(r => r.Items.Any(i => i.ProductStockId == request.ProductStockId.Value));

        var totalRecords = await query.CountAsync(ct);

        var rows = await query
            .OrderByDescending(r => r.CreatedAt)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(r => new
            {
                r.Id,
                r.Code,
                r.RequestType,
                r.ReasonUse,
                r.Justification,
                r.OutflowStatus,
                r.RequestedByUserId,
                RequestedByUserName = r.User.Fullname ?? string.Empty,
                RequestedByUserEmail = r.User.Profiles.Where(p => p.IsActive && p.DeletedAt == null).Select(p => p.Email).FirstOrDefault(),
                RequestedByUserPictureUrl = r.User.PictureUrl,
                WorkAreaName = r.WorkArea.WorkAreaName,
                CostCenterName = r.CostCenter.CostCenterName,
                WarehouseCode = r.Warehouse != null ? r.Warehouse.Code : null,
                EquipmentCode = r.Items.Select(i => i.Equipment != null ? i.Equipment.Code : null).FirstOrDefault(c => c != null),
                EquipmentBrand = r.Items.Select(i => i.Equipment != null ? i.Equipment.Brand : null).FirstOrDefault(b => b != null),
                EquipmentModel = r.Items.Select(i => i.Equipment != null ? i.Equipment.Model : null).FirstOrDefault(m => m != null),
                ItemsCount = r.Items.Count(i => i.IsActive && i.DeletedAt == null),
                TotalDispatched = r.Items.Where(i => i.IsActive && i.DeletedAt == null).Sum(i => i.RequestedQuantity),
                IsDispatched = r.InventoryOutput != null &&
                               r.InventoryOutput.DeletedAt == null &&
                               r.InventoryOutput.Status == InventoryOutputsStatus.Dispatched,
                r.CreatedAt
            })
            .ToListAsync(ct);

        var dispatchedIds = rows.Where(r => r.IsDispatched).Select(r => r.Id).ToList();
        var returnedByRequest = dispatchedIds.Count > 0
            ? await _unitOfWork.InventoryReturnItems.Entities
                .AsNoTracking()
                .Where(i =>
                    i.DeletedAt == null &&
                    i.InventoryReturn.DeletedAt == null &&
                    dispatchedIds.Contains(i.InventoryReturn.InventoryOutputRequestId) &&
                    i.InventoryReturn.Status != InventoryReturnStatus.Rejected &&
                    i.InventoryReturn.Status != InventoryReturnStatus.Annulled)
                .GroupBy(i => i.InventoryReturn.InventoryOutputRequestId)
                .Select(g => new { RequestId = g.Key, Total = g.Sum(x => x.ReturnedQuantity) })
                .ToDictionaryAsync(x => x.RequestId, x => x.Total, ct)
            : [];

        var mapped = rows.Select(r =>
        {
            var canGenerateReturn = r.IsDispatched
                && (isAdministrator || r.RequestedByUserId == request.UserId)
                && r.TotalDispatched > returnedByRequest.GetValueOrDefault(r.Id, 0m);

            return new GetInventoryOutputRequestDto
            {
                InventoryOutputRequestId = r.Id,
                Code = r.Code,
                RequestType = r.RequestType,
                SupplyRequestId = r.Id,
                SupplyRequestCode = r.Code,
                FuelRequestId = r.Id,
                FuelRequestCode = r.Code,
                PoCode = null,
                ReasonUse = r.ReasonUse,
                Justification = r.Justification,
                OutflowStatus = r.OutflowStatus,
                RequestedByUserId = r.RequestedByUserId,
                RequestedByUserName = r.RequestedByUserName,
                RequestedByUserEmail = r.RequestedByUserEmail,
                RequestedByUserPictureUrl = r.RequestedByUserPictureUrl,
                WorkAreaName = r.WorkAreaName,
                CostCenterName = r.CostCenterName,
                WarehouseCode = r.WarehouseCode,
                EquipmentCode = r.EquipmentCode,
                EquipmentBrand = r.EquipmentBrand,
                EquipmentModel = r.EquipmentModel,
                ItemsCount = r.ItemsCount,
                CreatedAt = r.CreatedAt,
                CanGenerateReturn = canGenerateReturn
            };
        }).ToList();

        return new PagedResponse<GetInventoryOutputRequestDto>(
            mapped,
            request.PageNumber,
            request.PageSize,
            totalRecords);
    }
}
