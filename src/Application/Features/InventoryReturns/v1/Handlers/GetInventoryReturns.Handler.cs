using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.InventoryReturns.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.InventoryReturns.v1.Queries;

namespace ERP.Core.Warehouse.Api.Application.Features.InventoryReturns.v1.Handlers;

public class GetInventoryReturnsHandler(IUnitOfWork unitOfWork, IErrorManager errorManager)
    : BaseValidatorHandler<GetInventoryReturnsQuery, PagedResponse<InventoryReturnDto>>(unitOfWork, errorManager)
{
    public override async Task<PagedResponse<InventoryReturnDto>> Handle(GetInventoryReturnsQuery request, CancellationToken ct)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode, ct);
        if (!access.IsSuccess) return access.ErrorResponse!;

        var query = _unitOfWork.InventoryReturns.Entities
            .AsNoTracking()
            .Include(r => r.InventoryOutputRequest)
                .ThenInclude(req => req.InventoryOutput)
            .Include(r => r.InventoryOutputRequest)
                .ThenInclude(req => req.Warehouse)
            .Include(r => r.Branch)
            .Include(r => r.WorkArea)
            .Include(r => r.CostCenter)
            .Include(r => r.RequestedByUser)
            .Include(r => r.Items)
            .Where(r => r.DeletedAt == null && r.Branch.CompanyId == request.CompanyId);

        if (request.BranchId.HasValue)
            query = query.Where(r => r.BranchId == request.BranchId.Value);

        if (request.WorkAreaId.HasValue)
            query = query.Where(r => r.WorkAreaId == request.WorkAreaId.Value);

        if (!string.IsNullOrWhiteSpace(request.Code))
        {
            var pattern = $"%{request.Code.Trim().ToLower()}%";
            query = query.Where(r => EF.Functions.Like(r.Code.ToLower(), pattern));
        }

        if (!string.IsNullOrWhiteSpace(request.OutputCode))
        {
            var pattern = $"%{request.OutputCode.Trim().ToLower()}%";
            query = query.Where(r =>
                r.InventoryOutputRequest.InventoryOutput != null &&
                EF.Functions.Like(r.InventoryOutputRequest.InventoryOutput.Code.ToLower(), pattern));
        }

        if (request.Status.HasValue)
            query = query.Where(r => r.Status == request.Status.Value);

        if (request.Reason.HasValue)
            query = query.Where(r => r.Reason == request.Reason.Value);

        var totalCount = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(r => r.CreatedAt)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(r => new InventoryReturnDto
            {
                InventoryReturnId = r.Id,
                Code = r.Code,
                InventoryOutputId = r.InventoryOutputRequest.InventoryOutput != null
                    ? r.InventoryOutputRequest.InventoryOutput.Id
                    : Guid.Empty,
                OutputCode = r.InventoryOutputRequest.InventoryOutput != null
                    ? r.InventoryOutputRequest.InventoryOutput.Code
                    : string.Empty,
                RequestCode = r.InventoryOutputRequest.Code,
                RequestType = r.InventoryOutputRequest.RequestType == OutputRequestType.Fuel ? "Fuel" : "Supply",
                Reason = r.Reason,
                Status = r.Status,
                ResolutionType = r.ResolutionType,
                WorkAreaName = r.WorkArea.WorkAreaName ?? string.Empty,
                CostCenterName = r.CostCenter.CostCenterName ?? string.Empty,
                WarehouseName = r.InventoryOutputRequest.Warehouse != null
                    ? r.InventoryOutputRequest.Warehouse.Code
                    : null,
                RequestedByUserName = r.RequestedByUser.Fullname ?? string.Empty,
                ItemsCount = r.Items.Count(i => i.DeletedAt == null),
                TotalReturnedQuantity = r.Items.Where(i => i.DeletedAt == null).Sum(i => i.ReturnedQuantity),
                CreatedAt = r.CreatedAt
            })
            .ToListAsync(ct);

        return new PagedResponse<InventoryReturnDto>(
            items,
            request.PageNumber,
            request.PageSize,
            totalCount);
    }
}
