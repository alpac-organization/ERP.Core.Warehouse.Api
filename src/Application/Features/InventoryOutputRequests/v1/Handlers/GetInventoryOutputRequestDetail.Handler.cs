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
using ERP.Core.Warehouse.Api.Application.Features.SupplyRequests.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.InventoryOutputRequests.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.InventoryOutputRequests.v1.Queries;

namespace ERP.Core.Warehouse.Api.Application.Features.InventoryOutputRequests.v1.Handlers;

public class GetInventoryOutputRequestDetailHandler(
    IUnitOfWork unitOfWork,
    IErrorManager errorManager,
    IMapper mapper)
    : BaseValidatorHandler<GetInventoryOutputRequestDetailQuery, GetInventoryOutputRequestDetailDto>(unitOfWork, errorManager)
{
    public override async Task<GetInventoryOutputRequestDetailDto> Handle(
        GetInventoryOutputRequestDetailQuery request,
        CancellationToken ct)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode, ct);
        if (!access.IsSuccess) return access.ErrorResponse!;

        var entity = await _unitOfWork.InventoryOutputRequests.Entities
            .AsNoTracking()
            .Include(r => r.User)
            .Include(r => r.WorkArea)
            .Include(r => r.CostCenter)
            .Include(r => r.Branch)
            .Include(r => r.Warehouse)
            .Include(r => r.Customer)
            .Include(r => r.InventoryOutput)
            .Include(r => r.Items)
                .ThenInclude(i => i.ProductStock)
                    .ThenInclude(ps => ps.Product)
                        .ThenInclude(p => p.UnitMeasure)
            .Include(r => r.Items)
                .ThenInclude(i => i.ProductStock)
                    .ThenInclude(ps => ps.CostCenter)
            .Include(r => r.Items)
                .ThenInclude(i => i.Equipment)
                    .ThenInclude(e => e!.EquipmentType)
            .Include(r => r.Items)
                .ThenInclude(i => i.Equipment)
                    .ThenInclude(e => e!.FuelTypes)
            .Where(r => r.Id == request.InventoryOutputRequestId && r.DeletedAt == null)
            .FirstOrDefaultAsync(ct);

        if (entity is null)
            return _errorManager.ThrowBadRequest<GetInventoryOutputRequestDetailDto>(
                "La solicitud de salida no existe.",
                "ERP:SUPPLY_REQUEST_NOT_FOUND");

        var approvedByUserChief = entity.ApprovedByUserChiefId.HasValue
            ? await _unitOfWork.Users.Entities
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == entity.ApprovedByUserChiefId.Value, ct)
            : null;

        var annulledByUserChief = entity.AnnulledByUserChiefId.HasValue
            ? await _unitOfWork.Users.Entities
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == entity.AnnulledByUserChiefId.Value, ct)
            : null;

        var activeItems = entity.Items
            .Where(i => i.IsActive && i.DeletedAt == null)
            .ToList();

        var firstItem = activeItems.FirstOrDefault() ?? entity.Items.FirstOrDefault();
        var firstEquipment = activeItems.Select(i => i.Equipment).FirstOrDefault(e => e != null);

        var (previousMileage, previousEngineHours) =
            entity.RequestType == OutputRequestType.Fuel && firstItem?.EquipmentId is Guid eqId
                ? await FuelRequestSharedHelper.GetPreviousFuelRequestReadingsAsync(
                    _unitOfWork, eqId, entity.Id, entity.CreatedAt, ct)
                : (null, null);

        var returnedByStock = await _unitOfWork.InventoryReturnItems.Entities
            .AsNoTracking()
            .Where(i =>
                i.DeletedAt == null &&
                i.InventoryReturn.DeletedAt == null &&
                i.InventoryReturn.InventoryOutputRequestId == entity.Id &&
                i.InventoryReturn.Status != InventoryReturnStatus.Rejected &&
                i.InventoryReturn.Status != InventoryReturnStatus.Annulled)
            .GroupBy(i => i.ProductStockId)
            .Select(g => new { ProductStockId = g.Key, Total = g.Sum(x => x.ReturnedQuantity) })
            .ToDictionaryAsync(x => x.ProductStockId, x => x.Total, ct);

        var itemDtos = mapper.Map<List<ItemDetail>>(activeItems);
        foreach (var itemDto in itemDtos)
        {
            var returned = returnedByStock.GetValueOrDefault(itemDto.ProductStockId, 0m);
            itemDto.ReturnedQuantity = returned;
            itemDto.RemainingReturnableQuantity = Math.Max(0m, itemDto.Amount - returned);
        }

        var output = entity.InventoryOutput is { DeletedAt: null } ? entity.InventoryOutput : null;
        var isRequesterOrAdmin =
            entity.RequestedByUserId == request.UserId ||
            access.Role?.RoleType == RoleType.Administrator;

        var firstQty = firstItem?.RequestedQuantity ?? 0m;
        var firstReturned = firstItem is not null
            ? returnedByStock.GetValueOrDefault(firstItem.ProductStockId, 0m)
            : 0m;

        return new GetInventoryOutputRequestDetailDto
        {
            InventoryOutputRequestId = entity.Id,
            Code = entity.Code,
            RequestType = entity.RequestType,
            SupplyRequestId = entity.Id,
            SupplyRequestCode = entity.Code,
            FuelRequestId = entity.Id,
            FuelRequestCode = entity.Code,
            PoCode = null,
            ReasonUse = entity.ReasonUse,
            Justification = entity.Justification,
            OutflowStatus = entity.OutflowStatus,
            RequestedByUserId = entity.RequestedByUserId,
            RequestedByUserName = entity.User?.Fullname ?? string.Empty,
            RequestedByUserEmail = entity.User?.Profiles.Where(p => p.IsActive && p.DeletedAt == null).Select(p => p.Email).FirstOrDefault(),
            RequestedByUserPictureUrl = entity.User?.PictureUrl,
            WorkAreaName = entity.WorkArea?.WorkAreaName,
            CostCenterName = entity.CostCenter?.CostCenterName,
            WarehouseCode = entity.Warehouse?.Code,
            EquipmentCode = firstEquipment?.Code,
            EquipmentBrand = firstEquipment?.Brand,
            EquipmentModel = firstEquipment?.Model,
            ItemsCount = itemDtos.Count,
            CreatedAt = entity.CreatedAt,

            WorkAreaInformation = mapper.Map<WorkAreaInformation>(entity.WorkArea),
            CostCenterInformation = mapper.Map<CostCenterInformation>(entity.CostCenter),
            BranchInformation = mapper.Map<BranchInformation>(entity.Branch),
            WarehouseInformation = entity.Warehouse is null ? null : mapper.Map<WarehouseInformation>(entity.Warehouse),
            OperationalOrderInformation = null,
            EquipmentInformation = firstEquipment is null ? null : mapper.Map<EquipmentInformation>(firstEquipment),
            CustomerInformation = entity.Customer is null ? null : mapper.Map<CustomerInformation>(entity.Customer),
            DucaOrTransportOrder = entity.DucaOrTransportOrder,

            Items = itemDtos,

            ProductStockId = firstItem?.ProductStockId,
            ProductStockName = firstItem?.ProductStock?.Product?.ProductName,
            RequestedQuantity = firstQty,
            RequestedQuantityLitters = firstQty * 3.78541m,
            UnitMeasureSymbol = firstItem?.ProductStock?.Product?.UnitMeasure?.Symbol,
            Mileage = firstItem?.MileageKm,
            EngineHours = firstItem?.EngineHours,
            PreviousMileage = previousMileage,
            PreviousEngineHours = previousEngineHours,
            ReturnedQuantity = firstReturned,
            RemainingReturnableQuantity = Math.Max(0m, firstQty - firstReturned),

            ApprovedByUserChiefName = approvedByUserChief?.Fullname,
            ApprovedByUserChiefPictureUrl = approvedByUserChief?.PictureUrl,
            ApprovedAt = entity.ApprovedAt ?? output?.CreatedAt,
            AnnulledByUserChiefName = annulledByUserChief?.Fullname,

            InventoryOutputId = output?.Id,
            InventoryOutputCode = output?.Code,
            InventoryOutputStatus = output?.Status,
            DispatchedAt = output?.DispatchedAt,
            CanGenerateReturn = output?.Status == InventoryOutputsStatus.Dispatched &&
                                isRequesterOrAdmin &&
                                itemDtos.Any(i => i.RemainingReturnableQuantity > 0)
        };
    }
}
