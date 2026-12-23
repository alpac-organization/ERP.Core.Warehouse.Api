using AutoMapper;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Inventory;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Helpers.Inventory;
using ERP.Core.Warehouse.Api.Application.Features.FuelRequests.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.FuelRequests.v1.Queries;

namespace ERP.Core.Warehouse.Api.Application.Features.FuelRequests.v1.Handlers;

public class GetFuelRequestsHandler(IUnitOfWork unitOfWork, IErrorManager errorManager, IMapper mapper)
    : BaseValidatorHandler<GetFuelRequestsQuery, PagedResponse<GetFuelRequestDto>>(unitOfWork, errorManager)
{
    public override async Task<PagedResponse<GetFuelRequestDto>> Handle(GetFuelRequestsQuery request, CancellationToken ct)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode, ct);
        if (!access.IsSuccess) return access.ErrorResponse!;

        if (access.Role?.RoleType is not (RoleType.Administrator or RoleType.Manager or RoleType.Supervisor or RoleType.Operator))
            return _errorManager.ThrowUnauthorized<PagedResponse<GetFuelRequestDto>>(
                "No tienes acceso a realizar esta acción", "ERP:INVALID_ACCESS");

        var branchId = access.Profile.BranchId;
        var isAdministrator = access.Role?.RoleType == RoleType.Administrator;

        var fuelRequestsQuery = _unitOfWork.InventoryOutputRequests.Entities
            .Where(r => r.RequestType == OutputRequestType.Fuel)
            .ApplyBaseSupplyRequestFilter(branchId, request.Code, request.Status, isAdministrator, request.CompanyId)
            .AsNoTracking();

        fuelRequestsQuery = ApplyRequestFilters(fuelRequestsQuery, request);
        fuelRequestsQuery = fuelRequestsQuery.ApplyRequestAccessFilter(access);

        var totalRecords = await fuelRequestsQuery.CountAsync(ct);

        var fuelRequests = await fuelRequestsQuery
            .Include(fr => fr.User)
            .Include(fr => fr.WorkArea)
            .Include(fr => fr.CostCenter)
            .Include(fr => fr.Items)
                .ThenInclude(i => i.Equipment)
            .Include(fr => fr.Items)
                .ThenInclude(i => i.ProductStock)
                    .ThenInclude(ps => ps.Product)
            .Include(fr => fr.Items)
                .ThenInclude(i => i.ProductStock)
                    .ThenInclude(ps => ps.UnitMeasure)
            .Include(fr => fr.InventoryOutput)
            .OrderByDescending(fr => fr.CreatedAt)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(ct);

        var fuelRequestsMapped = mapper.Map<List<GetFuelRequestDto>>(fuelRequests);

        var dispatchedOutputs = fuelRequests
            .Where(fr => fr.InventoryOutput is { DeletedAt: null, Status: InventoryOutputsStatus.Dispatched })
            .ToList();

        if (dispatchedOutputs.Count > 0)
        {
            var requestIds = dispatchedOutputs.Select(fr => fr.Id).ToList();
            var returnedByRequest = await _unitOfWork.InventoryReturnItems.Entities
                .AsNoTracking()
                .Where(i =>
                    i.DeletedAt == null &&
                    i.InventoryReturn.DeletedAt == null &&
                    requestIds.Contains(i.InventoryReturn.InventoryOutputRequestId) &&
                    i.InventoryReturn.Status != InventoryReturnStatus.Rejected &&
                    i.InventoryReturn.Status != InventoryReturnStatus.Annulled)
                .GroupBy(i => i.InventoryReturn.InventoryOutputRequestId)
                .Select(g => new { RequestId = g.Key, Total = g.Sum(x => x.ReturnedQuantity) })
                .ToDictionaryAsync(x => x.RequestId, x => x.Total, ct);

            var isAdmin = access.Role?.RoleType == RoleType.Administrator;
            var entityById = fuelRequests.ToDictionary(fr => fr.Id);

            foreach (var dto in fuelRequestsMapped)
            {
                if (!entityById.TryGetValue(dto.FuelRequestId, out var fr)) continue;
                if (fr.InventoryOutput is not { DeletedAt: null, Status: InventoryOutputsStatus.Dispatched }) continue;
                if (!isAdmin && fr.RequestedByUserId != request.UserId) continue;

                var totalDispatched = fr.Items
                    .Where(i => i.IsActive && i.DeletedAt == null)
                    .Sum(i => i.RequestedQuantity);
                var totalReturned = returnedByRequest.GetValueOrDefault(fr.Id, 0m);
                dto.CanGenerateReturn = totalDispatched > totalReturned;
            }
        }

        return new PagedResponse<GetFuelRequestDto>(
            fuelRequestsMapped,
            request.PageNumber,
            request.PageSize,
            totalRecords
        );
    }

    private static IQueryable<InventoryOutputRequest> ApplyRequestFilters(
        IQueryable<InventoryOutputRequest> query,
        GetFuelRequestsQuery request)
    {
        if (request.EquipmentId.HasValue)
            query = query.Where(fr => fr.Items.Any(i => i.EquipmentId == request.EquipmentId.Value));

        if (request.ProductStockId.HasValue)
            query = query.Where(fr => fr.Items.Any(i => i.ProductStockId == request.ProductStockId.Value));

        return query;
    }
}
