using AutoMapper;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Inventory;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Helpers.Inventory;
using ERP.Core.Warehouse.Api.Application.Features.SupplyRequests.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.SupplyRequests.v1.Queries;

namespace ERP.Core.Warehouse.Api.Application.Features.SupplyRequests.v1.Handlers;

public class GetSupplyRequestsHandler(IUnitOfWork unitOfWork, IErrorManager errorManager, IMapper mapper)
    : BaseValidatorHandler<GetSupplyRequestsQuery, PagedResponse<GetSupplyRequestDto>>(unitOfWork, errorManager)
{
    public override async Task<PagedResponse<GetSupplyRequestDto>> Handle(GetSupplyRequestsQuery request, CancellationToken ct)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode, ct);
        if (!access.IsSuccess) return access.ErrorResponse!;

        if (access.Role?.RoleType is not (RoleType.Administrator or RoleType.Manager or RoleType.Supervisor or RoleType.Operator))
            return _errorManager.ThrowUnauthorized<PagedResponse<GetSupplyRequestDto>>(
                "No tienes acceso a realizar esta acción", "ERP:INVALID_ACCESS");

        var branchId = access.Profile.BranchId;
        var isAdministrator = access.Role?.RoleType == RoleType.Administrator;

        var supplyRequestsQuery = _unitOfWork.SupplyRequests.Entities
            .ApplyBaseSupplyRequestFilter(branchId, request.Code, request.Status, isAdministrator, request.CompanyId)
            .AsNoTracking();

        supplyRequestsQuery = ApplyRequestFilters(supplyRequestsQuery, request);
        supplyRequestsQuery = supplyRequestsQuery.ApplyRequestAccessFilter(access);

        var totalRecords = await supplyRequestsQuery.CountAsync(ct);

        var supplyRequests = await supplyRequestsQuery
            .Include(sr => sr.User)
            .Include(sr => sr.SupplyRequestItems)
            .Include(sr => sr.OperationalOrder)
            .Include(sr => sr.WorkArea)
            .Include(sr => sr.Warehouse)
            .Include(sr => sr.InventoryOutput)
            .OrderByDescending(sr => sr.CreatedAt)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(ct);

        var supplyRequestsMapped = mapper.Map<List<GetSupplyRequestDto>>(supplyRequests);

        var dispatchedOutputs = supplyRequests
            .Where(sr => sr.InventoryOutput is { DeletedAt: null, Status: InventoryOutputsStatus.Dispatched })
            .ToList();

        if (dispatchedOutputs.Count > 0)
        {
            var outputIds = dispatchedOutputs.Select(sr => sr.InventoryOutput!.Id).ToList();
            var returnedByOutput = await _unitOfWork.InventoryReturnItems.Entities
                .AsNoTracking()
                .Where(i =>
                    i.DeletedAt == null &&
                    i.InventoryReturn.DeletedAt == null &&
                    outputIds.Contains(i.InventoryReturn.InventoryOutputId) &&
                    i.InventoryReturn.Status != InventoryReturnStatus.Rejected &&
                    i.InventoryReturn.Status != InventoryReturnStatus.Annulled)
                .GroupBy(i => i.InventoryReturn.InventoryOutputId)
                .Select(g => new { OutputId = g.Key, Total = g.Sum(x => x.ReturnedQuantity) })
                .ToDictionaryAsync(x => x.OutputId, x => x.Total, ct);

            var isAdmin = access.Role?.RoleType == RoleType.Administrator;
            var entityById = supplyRequests.ToDictionary(sr => sr.Id);

            foreach (var dto in supplyRequestsMapped)
            {
                if (!entityById.TryGetValue(dto.SupplyRequestId, out var sr)) continue;
                if (sr.InventoryOutput is not { DeletedAt: null, Status: InventoryOutputsStatus.Dispatched }) continue;
                if (!isAdmin && sr.RequestedByUserId != request.UserId) continue;

                var totalDispatched = sr.SupplyRequestItems
                    .Where(i => i.IsActive && i.DeletedAt == null)
                    .Sum(i => i.Amount);
                var totalReturned = returnedByOutput.GetValueOrDefault(sr.InventoryOutput.Id, 0m);

                dto.CanGenerateReturn = totalDispatched > totalReturned;
            }
        }

        return new PagedResponse<GetSupplyRequestDto>(
            supplyRequestsMapped,
            request.PageNumber,
            request.PageSize,
            totalRecords
        );

    }

    #region Filtros de busqueda
    private static IQueryable<SupplyRequest> ApplyRequestFilters(IQueryable<SupplyRequest> query,
        GetSupplyRequestsQuery request)
    {
        if (request.ReasonUse.HasValue) query = query.Where(sr => sr.SupplyRequestItems.Any(i => i.ReasonUse == request.ReasonUse));

        if (!string.IsNullOrEmpty(request.PoCode)) query = query.Where(sr => sr.OperationalOrder.PoCode != null && sr.OperationalOrder.PoCode.Contains(request.PoCode));

        return query;
    }
    #endregion Filtros de busqueda
}