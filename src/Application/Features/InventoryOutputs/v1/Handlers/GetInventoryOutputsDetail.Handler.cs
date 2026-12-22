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
            .Include(o => o.SupplyRequest)
                .ThenInclude(s => s.User)
            .Include(o => o.SupplyRequest)
                .ThenInclude(s => s.Customer)
            .Include(o => o.SupplyRequest)
                .ThenInclude(s => s.Equipment)
                    .ThenInclude(e => e!.EquipmentType)
            .Include(o => o.SupplyRequest)
                .ThenInclude(s => s.Equipment)
                    .ThenInclude(e => e!.FuelTypes)
            .Include(o => o.SupplyRequest)
                .ThenInclude(s => s.WorkArea)
            .Include(o => o.SupplyRequest)
                .ThenInclude(s => s.CostCenter)
            .Include(o => o.SupplyRequest)
                .ThenInclude(s => s.Branch)
            .Include(o => o.SupplyRequest)
                .ThenInclude(s => s.Warehouse)
            .Include(o => o.SupplyRequest)
                .ThenInclude(s => s.OperationalOrder)
            .Include(o => o.SupplyRequest)
                .ThenInclude(s => s.SupplyRequestItems)
                    .ThenInclude(item => item.ProductStock)
                        .ThenInclude(stock => stock.Product)
                            .ThenInclude(product => product.UnitMeasure)
            .Include(o => o.SupplyRequest)
                .ThenInclude(s => s.SupplyRequestItems)
                    .ThenInclude(item => item.ProductStock)
                        .ThenInclude(stock => stock.UnitMeasure)
            .Include(o => o.FuelRequest)
                .ThenInclude(f => f.User)
            .Include(o => o.FuelRequest)
                .ThenInclude(f => f.WorkArea)
            .Include(o => o.FuelRequest)
                .ThenInclude(f => f.CostCenter)
            .Include(o => o.FuelRequest)
                .ThenInclude(f => f.Branch)
            .Include(o => o.FuelRequest)
                .ThenInclude(f => f.Equipment)
                    .ThenInclude(e => e.EquipmentType)
            .Include(o => o.FuelRequest)
                .ThenInclude(f => f.Equipment)
                    .ThenInclude(e => e.FuelTypes)
            .Include(o => o.FuelRequest)
                .ThenInclude(f => f.Warehouse)
            .Include(o => o.FuelRequest)
                .ThenInclude(f => f.ProductStock)
                    .ThenInclude(stock => stock.Product)
                        .ThenInclude(product => product.UnitMeasure)
            .Include(o => o.FuelRequest)
                .ThenInclude(f => f.ProductStock)
                    .ThenInclude(stock => stock.UnitMeasure)
            .Include(o => o.FuelRequest)
                .ThenInclude(f => f.UnitMeasure)
            .Include(o => o.FuelRequest)
                .ThenInclude(f => f.Customer)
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

        var stockEntities = new List<ERP.Core.Database.Domain.Entities.Inventory.ProductStock>();
        if (output.FuelRequest?.ProductStock != null)
        {
            stockEntities.Add(output.FuelRequest.ProductStock);
        }
        else if (output.SupplyRequest?.SupplyRequestItems.Any(item => item.ProductStock != null) == true)
        {
            stockEntities.AddRange(output.SupplyRequest.SupplyRequestItems
                .Where(item => item.ProductStock != null)
                .GroupBy(item => item.ProductStockId)
                .Select(group => group.First().ProductStock!));
        }

        var outputReturns = await _unitOfWork.InventoryReturns.Entities
            .AsNoTracking()
            .Include(r => r.RequestedByUser)
            .Include(r => r.ApprovedByUser)
            .Include(r => r.Items)
                .ThenInclude(i => i.UnitMeasure)
            .Where(r => r.InventoryOutputId == output.Id && r.DeletedAt == null)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(ct);

        var activeReturnedByStock = outputReturns
            .Where(r => r.Status is not (InventoryReturnStatus.Rejected or InventoryReturnStatus.Annulled))
            .SelectMany(r => r.Items.Where(i => i.DeletedAt == null))
            .GroupBy(i => i.ProductStockId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.ReturnedQuantity));

        var dispatchedByStock = new Dictionary<Guid, decimal>();
        if (output.FuelRequest?.ProductStock != null)
        {
            dispatchedByStock[output.FuelRequest.ProductStockId] = output.FuelRequest.RequestedQuantity;
        }
        else if (output.SupplyRequest?.SupplyRequestItems != null)
        {
            foreach (var item in output.SupplyRequest.SupplyRequestItems.Where(i => i.IsActive && i.DeletedAt == null))
            {
                dispatchedByStock[item.ProductStockId] =
                    dispatchedByStock.GetValueOrDefault(item.ProductStockId) + item.Amount;
            }
        }

        detail.Returns = [.. outputReturns.Select(r =>
        {
            var activeItems = r.Items.Where(i => i.DeletedAt == null).ToList();
            var distinctUnitNames = activeItems
                .Select(i => i.UnitMeasure?.Name)
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Distinct()
                .ToList();
            var distinctUnitSymbols = activeItems
                .Select(i => i.UnitMeasure?.Symbol)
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
                RequestedByUserEmail = r.RequestedByUser?.Email,
                RequestedByUserPictureUrl = r.RequestedByUser?.PictureUrl,
                ApprovedByUserName = r.ApprovedByUser?.Fullname,
                ApprovedByUserEmail = r.ApprovedByUser?.Email,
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
                var unitMeasure = stock.UnitMeasure ?? stock.Product?.UnitMeasure;

                return new InventoryOutputStockInformationDto
                {
                    InventoryStockId = stock.Id,
                    ProductId = stock.ProductId,
                    ProductCode = stock.Product?.Code,
                    AvailableQuantity = stock.AvailableQuantity,
                    WeightedAverageCost = stock.WeightedAverageCost,
                    Status = stock.Status,
                    UnitMeasureId = stock.UnitMeasureId,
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
                .FirstOrDefaultAsync(u => u.Id == output.DispatchedByUserId.Value, ct);

            detail.DispatchedByUserName = dispatchUser?.Fullname;
            detail.DispatchedByUserEmail = dispatchUser?.Email;
            detail.DispatchedByUserPictureUrl = dispatchUser?.PictureUrl;
        }

        var requestingUser = output.SupplyRequest?.User ?? output.FuelRequest?.User;
        detail.RequestedByUserEmail = requestingUser?.Email;
        detail.RequestedByUserPictureUrl = requestingUser?.PictureUrl;
        detail.ApprovedAt = output.CreatedAt;

        if (detail.SupplyRequestDetail is not null && output.SupplyRequest != null)
        {
            var approvedBy = output.SupplyRequest.ApprovedByUserChiefId.HasValue
                ? await _unitOfWork.Users.Entities
                    .AsNoTracking()
                    .FirstOrDefaultAsync(u => u.Id == output.SupplyRequest.ApprovedByUserChiefId.Value, ct)
                : null;

            var annulledBy = output.SupplyRequest.AnnulledByUserChiefId.HasValue
                ? await _unitOfWork.Users.Entities
                    .AsNoTracking()
                    .FirstOrDefaultAsync(u => u.Id == output.SupplyRequest.AnnulledByUserChiefId.Value, ct)
                : null;

            detail.SupplyRequestDetail.ApprovedByUserChiefName = approvedBy?.Fullname;
            detail.SupplyRequestDetail.AnnulledByUserChiefName = annulledBy?.Fullname;
            detail.ApprovedByUserEmail = approvedBy?.Email;
            detail.ApprovedByUserPictureUrl = approvedBy?.PictureUrl;

            detail.SupplyRequestDetail.EquipmentInformation = output.SupplyRequest.Equipment is null
                ? null
                : mapper.Map<EquipmentInformation>(output.SupplyRequest.Equipment);

            detail.SupplyRequestDetail.CustomerInformation = output.SupplyRequest.Customer is null
                ? null
                : mapper.Map<CustomerInformation>(output.SupplyRequest.Customer);

            detail.SupplyRequestDetail.DucaOrTransportOrder = output.SupplyRequest.DucaOrTransportOrder;
        }

        if (detail.FuelRequestDetail is not null && output.FuelRequest != null)
        {
            var approvedBy = output.FuelRequest.ApprovedByUserChiefId.HasValue
                ? await _unitOfWork.Users.Entities
                    .AsNoTracking()
                    .FirstOrDefaultAsync(u => u.Id == output.FuelRequest.ApprovedByUserChiefId.Value, ct)
                : null;

            var annulledBy = output.FuelRequest.AnnulledByUserChiefId.HasValue
                ? await _unitOfWork.Users.Entities
                    .AsNoTracking()
                    .FirstOrDefaultAsync(u => u.Id == output.FuelRequest.AnnulledByUserChiefId.Value, ct)
                : null;

            detail.FuelRequestDetail.ApprovedByUserChiefName = approvedBy?.Fullname;
            detail.FuelRequestDetail.AnnulledByUserChiefName = annulledBy?.Fullname;
            detail.ApprovedByUserEmail = approvedBy?.Email;
            detail.ApprovedByUserPictureUrl = approvedBy?.PictureUrl;

            detail.FuelRequestDetail.WarehouseInformation = output.FuelRequest.Warehouse is null
                ? null!
                : mapper.Map<WarehouseInformation>(output.FuelRequest.Warehouse);

            detail.FuelRequestDetail.EquipmentInformation = output.FuelRequest.Equipment is null
                ? null!
                : mapper.Map<EquipmentInformation>(output.FuelRequest.Equipment);

            detail.FuelRequestDetail.CustomerInformation = output.FuelRequest.Customer is null
                ? null!
                : mapper.Map<CustomerInformation>(output.FuelRequest.Customer);

            var (previousMileage, previousEngineHours) =
                await FuelRequestSharedHelper.GetPreviousFuelRequestReadingsAsync(
                    _unitOfWork,
                    output.FuelRequest.EquipmentId,
                    output.FuelRequest.Id,
                    output.FuelRequest.CreatedAt,
                    ct);

            detail.FuelRequestDetail.PreviousMileage = previousMileage;
            detail.FuelRequestDetail.PreviousEngineHours = previousEngineHours;
        }

        return detail;
    }
}