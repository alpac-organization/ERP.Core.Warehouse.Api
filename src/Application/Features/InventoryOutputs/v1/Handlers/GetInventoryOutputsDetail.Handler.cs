using AutoMapper;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Helpers.Inventory;
using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Dtos.Operational;
using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Dtos.Warehouse;
using ERP.Core.Warehouse.Api.Application.Features.InventoryOutputs.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.InventoryOutputs.v1.Queries;

using OutputEntity = ERP.Core.Database.Domain.Entities.Inventory.InventoryOutputs;

namespace ERP.Core.Warehouse.Api.Application.Features.InventoryOutputs.v1.Handlers;

public class GetInventoryOutputsDetailHandler(IUnitOfWork unitOfWork, IErrorManager errorManager, IMapper mapper)
    : BaseValidatorHandler<GetInventoryOutputsDetailQuery, GetInventoryOutputDetailDto>(unitOfWork, errorManager)
{
    public override async Task<GetInventoryOutputDetailDto> Handle(GetInventoryOutputsDetailQuery request, CancellationToken ct)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode, ct);
        if (!access.IsSuccess) return access.ErrorResponse!;

        var roleType = access.Role?.RoleType;
        var isAdministrator = roleType == RoleType.Administrator;
        var isManagerOrSupervisor = roleType is RoleType.Manager or RoleType.Supervisor;

        var outputQuery = _unitOfWork.InventoryOutputs.Entities
            .Cast<OutputEntity>()
            .AsNoTracking()
            .Include(o => o.Branch)
            .Include(o => o.WorkArea)
            .Include(o => o.CostCenter)
            .Include(o => o.InventoryOutputRequest)
                .ThenInclude(r => r.User)
            .Include(o => o.InventoryOutputRequest)
                .ThenInclude(r => r.Customer)
            .Include(o => o.InventoryOutputRequest)
                .ThenInclude(r => r.WorkArea)
            .Include(o => o.InventoryOutputRequest)
                .ThenInclude(r => r.CostCenter)
            .Include(o => o.InventoryOutputRequest)
                .ThenInclude(r => r.Branch)
            .Include(o => o.InventoryOutputRequest)
                .ThenInclude(r => r.Warehouse)
            .Include(o => o.InventoryOutputRequest)
                .ThenInclude(r => r.Items)
                    .ThenInclude(item => item.Equipment)
                        .ThenInclude(e => e!.EquipmentType)
            .Include(o => o.InventoryOutputRequest)
                .ThenInclude(r => r.Items)
                    .ThenInclude(item => item.Equipment)
                        .ThenInclude(e => e!.FuelTypes)
            .Include(o => o.InventoryOutputRequest)
                .ThenInclude(r => r.Items)
                    .ThenInclude(item => item.ProductStock)
                        .ThenInclude(stock => stock.Product)
                            .ThenInclude(product => product.UnitMeasure)
            .Include(o => o.ReasonsInventoryRemoval)
            .Where(o => o.Id == request.InventoryOutputId && o.DeletedAt == null)
            .Where(o => o.Branch.CompanyId == request.CompanyId);

        if (isManagerOrSupervisor)
        {
            outputQuery = outputQuery.Where(o => o.BranchId == access.Profile.BranchId);
        }
        else if (!isAdministrator)
        {
            outputQuery = outputQuery
                .Where(o => o.BranchId == access.Profile.BranchId)
                .Where(o => o.WorkAreaId == access.Profile.AreaId);
        }

        var output = await outputQuery.FirstOrDefaultAsync(ct);

        if (output is null)
            return _errorManager.ThrowNotFound<GetInventoryOutputDetailDto>(
                "La salida de inventario no fue encontrada.", "ERP:INVENTORY_OUTPUT_NOT_FOUND");

        var detail = mapper.Map<GetInventoryOutputDetailDto>(output);
        detail.Observations = InventoryOutputEvidenceHelper.ExtractObservations(output.Observations);
        detail.EvidenceImages = InventoryOutputEvidenceHelper.ExtractEvidenceImages(output.Observations);

        var outputReq = output.InventoryOutputRequest;
        var activeRequestItems = outputReq?.Items
            .Where(i => i.IsActive && i.DeletedAt == null)
            .ToList() ?? [];

        var stockEntities = activeRequestItems
            .Where(item => item.ProductStock != null)
            .GroupBy(item => item.ProductStockId)
            .Select(group => group.First().ProductStock!)
            .ToList();

        var outputReturns = await _unitOfWork.InventoryReturns.Entities
            .AsNoTracking()
            .Include(r => r.RequestedByUser)
            .Include(r => r.ApprovedByUser)
            .Include(r => r.Items)
                .ThenInclude(i => i.ProductStock)
                    .ThenInclude(ps => ps.Product)
                        .ThenInclude(p => p.UnitMeasure)
            .Where(r => r.InventoryOutputRequestId == output.InventoryOutputRequestId && r.DeletedAt == null)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(ct);

        var activeReturnedByStock = outputReturns
            .Where(r => r.Status is not (InventoryReturnStatus.Rejected or InventoryReturnStatus.Annulled))
            .SelectMany(r => r.Items.Where(i => i.DeletedAt == null))
            .GroupBy(i => i.ProductStockId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.ReturnedQuantity));

        var dispatchedByStock = activeRequestItems
            .GroupBy(i => i.ProductStockId)
            .ToDictionary(g => g.Key, g => g.Sum(i => i.RequestedQuantity));

        detail.Returns = [.. outputReturns.Select(r =>
        {
            var activeItems = r.Items.Where(i => i.DeletedAt == null).ToList();
            var distinctUnitNames = activeItems
                .Select(i => i.ProductStock?.Product?.UnitMeasure?.Name)
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Distinct()
                .ToList();
            var distinctUnitSymbols = activeItems
                .Select(i => i.ProductStock?.Product?.UnitMeasure?.Symbol)
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Distinct()
                .ToList();

            return new InventoryOutputReturnSummaryDto
            {
                InventoryReturnId = r.Id,
                Code = r.Code,
                Reason = r.Reason,
                Status = r.Status,
                ResolutionType = r.ResolutionType,
                TotalReturnedQuantity = activeItems.Sum(i => i.ReturnedQuantity),
                UnitMeasureName = distinctUnitNames.Count == 1 ? distinctUnitNames[0] : null,
                UnitMeasureSymbol = distinctUnitSymbols.Count == 1 ? distinctUnitSymbols[0] : null,
                RequestedByUserName = r.RequestedByUser?.Fullname ?? string.Empty,
                RequestedByUserEmail = r.RequestedByUser != null
                    ? r.RequestedByUser.Profiles.Where(p => p.IsActive && p.DeletedAt == null).Select(p => p.Email).FirstOrDefault()
                    : null,
                RequestedByUserPictureUrl = r.RequestedByUser?.PictureUrl,
                ApprovedByUserName = r.ApprovedByUser?.Fullname,
                ApprovedByUserEmail = r.ApprovedByUser != null
                    ? r.ApprovedByUser.Profiles.Where(p => p.IsActive && p.DeletedAt == null).Select(p => p.Email).FirstOrDefault()
                    : null,
                ApprovedByUserPictureUrl = r.ApprovedByUser?.PictureUrl,
                ApprovedAt = r.ApprovedAt,
                CreatedAt = r.CreatedAt
            };
        })];

        if (stockEntities.Count > 0)
        {
            var stockIds = stockEntities.Select(s => s.Id).Distinct().ToList();
            var reservedByStock = await StockReservationHelper.GetReservedQuantitiesByStockAsync(
                _unitOfWork,
                stockIds,
                ct);

            detail.InventoryStockInformations = [.. stockEntities.Select(stock =>
            {
                var reserved = reservedByStock.GetValueOrDefault(stock.Id, 0m);
                var dispatched = dispatchedByStock.GetValueOrDefault(stock.Id, 0m);
                var returned = activeReturnedByStock.GetValueOrDefault(stock.Id, 0m);
                var used = Math.Max(0m, dispatched - returned);
                var unitMeasure = stock.Product?.UnitMeasure;

                return new InventoryOutputStockInformationDto
                {
                    InventoryStockId = stock.Id,
                    ProductId = stock.ProductId,
                    ProductCode = stock.Product?.Code,
                    AvailableQuantity = stock.AvailableQuantity,
                    WeightedAverageCost = stock.WeightedAverageCost,
                    Status = stock.Status,
                    UnitMeasureId = stock.Product?.UnitMeasureId ?? Guid.Empty,
                    ReservedQuantity = reserved,
                    RealAvailableQuantity = stock.AvailableQuantity + reserved,
                    DispatchedQuantity = dispatched,
                    ReturnedQuantity = returned,
                    UsedQuantity = used,
                    UnitMeasureName = unitMeasure?.Name,
                    UnitMeasureSymbol = unitMeasure?.Symbol
                };
            })];
        }

        if (output.DispatchedByUserId.HasValue)
        {
            var dispatchUser = await _unitOfWork.Users.Entities
                .AsNoTracking()
                .Include(u => u.Profiles.Where(p => p.IsActive && p.DeletedAt == null))
                .FirstOrDefaultAsync(u => u.Id == output.DispatchedByUserId.Value, ct);

            detail.DispatchedByUserName = dispatchUser?.Fullname;
            detail.DispatchedByUserEmail = dispatchUser?.Profiles.FirstOrDefault()?.Email;
            detail.DispatchedByUserPictureUrl = dispatchUser?.PictureUrl;
        }

        detail.RequestedByUserEmail = outputReq?.User?.Profiles.Where(p => p.IsActive && p.DeletedAt == null).Select(p => p.Email).FirstOrDefault();
        detail.RequestedByUserPictureUrl = outputReq?.User?.PictureUrl;
        detail.ApprovedAt = outputReq?.ApprovedAt ?? output.CreatedAt;

        if (outputReq is not null)
        {
            var approvedBy = outputReq.ApprovedByUserChiefId.HasValue
                ? await _unitOfWork.Users.Entities
                    .AsNoTracking()
                    .Include(u => u.Profiles.Where(p => p.IsActive && p.DeletedAt == null))
                    .FirstOrDefaultAsync(u => u.Id == outputReq.ApprovedByUserChiefId.Value, ct)
                : null;

            var annulledBy = outputReq.AnnulledByUserChiefId.HasValue
                ? await _unitOfWork.Users.Entities
                    .AsNoTracking()
                    .FirstOrDefaultAsync(u => u.Id == outputReq.AnnulledByUserChiefId.Value, ct)
                : null;

            detail.ApprovedByUserEmail = approvedBy?.Profiles.FirstOrDefault()?.Email;
            detail.ApprovedByUserPictureUrl = approvedBy?.PictureUrl;

            var firstEquipment = activeRequestItems.Select(i => i.Equipment).FirstOrDefault(e => e != null);

            if (detail.SupplyRequestDetail is not null)
            {
                detail.SupplyRequestDetail.ApprovedByUserChiefName = approvedBy?.Fullname;
                detail.SupplyRequestDetail.AnnulledByUserChiefName = annulledBy?.Fullname;
                detail.SupplyRequestDetail.EquipmentInformation = firstEquipment is null
                    ? null
                    : mapper.Map<EquipmentInformation>(firstEquipment);
                detail.SupplyRequestDetail.CustomerInformation = outputReq.Customer is null
                    ? null
                    : mapper.Map<CustomerInformation>(outputReq.Customer);
                detail.SupplyRequestDetail.DucaOrTransportOrder = outputReq.DucaOrTransportOrder;
            }

            if (detail.FuelRequestDetail is not null)
            {
                detail.FuelRequestDetail.ApprovedByUserChiefName = approvedBy?.Fullname;
                detail.FuelRequestDetail.AnnulledByUserChiefName = annulledBy?.Fullname;
                detail.FuelRequestDetail.WarehouseInformation = outputReq.Warehouse is null
                    ? null!
                    : mapper.Map<WarehouseInformation>(outputReq.Warehouse);
                detail.FuelRequestDetail.EquipmentInformation = firstEquipment is null
                    ? null!
                    : mapper.Map<EquipmentInformation>(firstEquipment);
                detail.FuelRequestDetail.CustomerInformation = outputReq.Customer is null
                    ? null!
                    : mapper.Map<CustomerInformation>(outputReq.Customer);

                var firstFuelItem = activeRequestItems.FirstOrDefault();
                if (firstFuelItem?.EquipmentId is Guid eqId)
                {
                    var (previousMileage, previousEngineHours) =
                        await FuelRequestSharedHelper.GetPreviousFuelRequestReadingsAsync(
                            _unitOfWork,
                            eqId,
                            outputReq.Id,
                            outputReq.CreatedAt,
                            ct);

                    detail.FuelRequestDetail.PreviousMileage = previousMileage;
                    detail.FuelRequestDetail.PreviousEngineHours = previousEngineHours;
                }
            }
        }

        return detail;
    }
}
