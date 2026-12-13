using AutoMapper;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Helpers.Inventory;
using ERP.Core.Warehouse.Api.Application.Features.InventoryOutputs.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.InventoryOutputs.v1.Queries;

using OutputEntity = ERP.Core.Database.Domain.Entities.Inventory.InventoryOutputs;

namespace ERP.Core.Warehouse.Api.Application.Features.InventoryOutputs.v1.Handlers;

public class GetInventoryOutputsHandler(IUnitOfWork unitOfWork, IErrorManager errorManager, IMapper mapper)
    : BaseValidatorHandler<GetInventoryOutputsQuery, PagedResponse<GetInventoryOutputDto>>(unitOfWork, errorManager)
{
    public override async Task<PagedResponse<GetInventoryOutputDto>> Handle(GetInventoryOutputsQuery request, CancellationToken ct)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode, ct);
        if (!access.IsSuccess) return access.ErrorResponse!;

        var roleType = access.Role?.RoleType;
        var isAdministrator = roleType == RoleType.Administrator;
        var isManagerOrSupervisor = roleType is RoleType.Manager or RoleType.Supervisor;

        var outputsQuery = _unitOfWork.InventoryOutputs.Entities
            .Where(output => output.DeletedAt == null)
            .Where(output => output.Branch.CompanyId == request.CompanyId)
            .AsNoTracking();

        if (isManagerOrSupervisor)
        {
            outputsQuery = outputsQuery.Where(output => output.BranchId == access.Profile.BranchId);
        }
        else if (!isAdministrator)
        {
            outputsQuery = outputsQuery
                .Where(output => output.BranchId == access.Profile.BranchId)
                .Where(output => output.WorkAreaId == access.Profile.AreaId);
        }

        outputsQuery = ApplyRequestFilters(outputsQuery, request);

        var totalRecords = await outputsQuery.CountAsync(ct);

        var outputs = await outputsQuery
            .Include(output => output.Branch)
            .Include(output => output.WorkArea)
            .Include(output => output.CostCenter)
            .Include(output => output.SupplyRequest)
                .ThenInclude(sr => sr.SupplyRequestItems)
            .Include(output => output.FuelRequest)
            .Include(output => output.ReasonsInventoryRemoval)
            .OrderByDescending(output => output.CreatedAt)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(ct);

        var outputsMapped = mapper.Map<List<GetInventoryOutputDto>>(outputs);

        if (outputs.Count > 0)
        {
            var outputIds = outputs.Select(o => o.Id).ToList();
            var returnsByOutput = await _unitOfWork.InventoryReturns.Entities
                .AsNoTracking()
                .Where(r =>
                    r.DeletedAt == null &&
                    outputIds.Contains(r.InventoryOutputId) &&
                    r.Status != InventoryReturnStatus.Rejected &&
                    r.Status != InventoryReturnStatus.Annulled)
                .Select(r => new
                {
                    r.InventoryOutputId,
                    r.CreatedAt,
                    ReturnedQty = r.Items.Where(i => i.DeletedAt == null).Sum(i => i.ReturnedQuantity)
                })
                .ToListAsync(ct);

            var returnsLookup = returnsByOutput
                .GroupBy(r => r.InventoryOutputId)
                .ToDictionary(
                    g => g.Key,
                    g => (
                        TotalReturned: g.Sum(x => x.ReturnedQty),
                        LastReturnedAt: g.Max(x => (DateTime?)x.CreatedAt)
                    ));

            var outputEntityById = outputs.ToDictionary(o => o.Id);

            foreach (var dto in outputsMapped)
            {
                if (!outputEntityById.TryGetValue(dto.InventoryOutputId, out var entity)) continue;

                dto.DispatchedAt = entity.DispatchedAt;
                dto.Observations = InventoryOutputEvidenceHelper.ExtractObservations(entity.Observations);

                var totalDispatched = entity.FuelRequest != null
                    ? entity.FuelRequest.RequestedQuantity
                    : entity.SupplyRequest?.SupplyRequestItems
                        .Where(i => i.IsActive && i.DeletedAt == null)
                        .Sum(i => i.Amount) ?? 0m;

                var returnInfo = returnsLookup.GetValueOrDefault(dto.InventoryOutputId);
                dto.TotalDispatchedQuantity = totalDispatched;
                dto.TotalReturnedQuantity = returnInfo.TotalReturned;
                dto.TotalUsedQuantity = Math.Max(0m, totalDispatched - returnInfo.TotalReturned);
                dto.LastReturnedAt = returnInfo.LastReturnedAt;
            }
        }

        return new PagedResponse<GetInventoryOutputDto>(
            outputsMapped,
            request.PageNumber,
            request.PageSize,
            totalRecords
        );
    }

    private static IQueryable<OutputEntity> ApplyRequestFilters(
        IQueryable<OutputEntity> query,
        GetInventoryOutputsQuery request)
    {
        if (!string.IsNullOrEmpty(request.OutputCode))
            query = query.Where(output => output.Code != null && output.Code.Contains(request.OutputCode));

        if (!string.IsNullOrEmpty(request.RequestType) &&
            request.RequestType.Equals("Supply", StringComparison.OrdinalIgnoreCase))
            query = query.Where(output => output.SupplyRequestId.HasValue);

        if (!string.IsNullOrEmpty(request.RequestType) &&
            request.RequestType.Equals("Fuel", StringComparison.OrdinalIgnoreCase))
            query = query.Where(output => output.FuelRequestId.HasValue);

        if (request.Status.HasValue)
            query = query.Where(output => output.Status == request.Status.Value);

        if (!string.IsNullOrEmpty(request.SupplyRequestCode))
            query = query.Where(output => output.SupplyRequest != null
                && output.SupplyRequest.Code != null
                && output.SupplyRequest.Code.Contains(request.SupplyRequestCode));

        if (!string.IsNullOrEmpty(request.FuelRequestCode))
            query = query.Where(output => output.FuelRequest != null
                && output.FuelRequest.Code != null
                && output.FuelRequest.Code.Contains(request.FuelRequestCode));

        if (request.ReasonInventoryRemovalId.HasValue)
            query = query.Where(output => output.ReasonsInventoryRemovalId == request.ReasonInventoryRemovalId.Value);

        return query;
    }
}