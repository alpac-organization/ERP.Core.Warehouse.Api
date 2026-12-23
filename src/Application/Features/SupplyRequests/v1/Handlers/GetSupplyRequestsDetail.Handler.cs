using AutoMapper;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Features.SupplyRequests.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.SupplyRequests.v1.Queries;

namespace ERP.Core.Warehouse.Api.Application.Features.SupplyRequests.v1.Handlers;

public class GetSupplyRequestsDetailHandler(IUnitOfWork unitOfWork, IErrorManager errorManager, IMapper mapper)
    : BaseValidatorHandler<GetSupplyRequestsDetailQuery, GetSupplyRequestDetailDto>(unitOfWork, errorManager)
{
    public override async Task<GetSupplyRequestDetailDto> Handle(GetSupplyRequestsDetailQuery request, CancellationToken ct)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode, ct);
        if (!access.IsSuccess) return access.ErrorResponse!;

        var supplyRequestsDetail = await _unitOfWork.SupplyRequests.Entities
            .Include(sr => sr.User)
            .Include(sr => sr.WorkArea)
            .Include(sr => sr.CostCenter)
            .Include(sr => sr.Branch)
            .Include(sr => sr.Warehouse)
            .Include(sr => sr.OperationalOrder)
            .Include(sr => sr.Equipment)
                .ThenInclude(e => e!.EquipmentType)
            .Include(sr => sr.Equipment)
                .ThenInclude(e => e!.FuelTypes)
            .Include(sr => sr.Customer)
            .Include(sr => sr.InventoryOutput)
            .Include(sr => sr.SupplyRequestItems)
                .ThenInclude(sri => sri.ProductStock)
                    .ThenInclude(ps => ps.Product)
            .Include(sr => sr.SupplyRequestItems)
                .ThenInclude(sri => sri.ProductStock)
                    .ThenInclude(ps => ps.UnitMeasure)
            .Include(sr => sr.SupplyRequestItems)
                .ThenInclude(sri => sri.ProductStock)
                    .ThenInclude(ps => ps.CostCenter)
            .Include(sr => sr.SupplyRequestItems)
                .ThenInclude(sri => sri.Equipment)
                    .ThenInclude(e => e!.EquipmentType)
            .Include(sr => sr.SupplyRequestItems)
                .ThenInclude(sri => sri.Equipment)
                    .ThenInclude(e => e!.FuelTypes)
            .Where(sr => sr.Id == request.SupplyRequestId && sr.DeletedAt == null)
            .FirstOrDefaultAsync(ct);

        if (supplyRequestsDetail is null) return _errorManager.ThrowBadRequest<GetSupplyRequestDetailDto>(
            "La solicitud de suministro no existe",
            "ERP:SUPPLY_REQUEST_NOT_FOUND");

        var approvedByUserChief = supplyRequestsDetail.ApprovedByUserChiefId.HasValue
            ? await _unitOfWork.Users.Entities
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == supplyRequestsDetail.ApprovedByUserChiefId.Value, ct)
            : null;

        var annulledByUserChief = supplyRequestsDetail.AnnulledByUserChiefId.HasValue
            ? await _unitOfWork.Users.Entities
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == supplyRequestsDetail.AnnulledByUserChiefId.Value, ct)
            : null;

        var supplyRequestsMapped = mapper.Map<GetSupplyRequestDetailDto>(supplyRequestsDetail);

        supplyRequestsMapped.ApprovedByUserChiefName = approvedByUserChief?.Fullname;
        supplyRequestsMapped.ApprovedByUserChiefPictureUrl = approvedByUserChief?.PictureUrl;
        supplyRequestsMapped.AnnulledByUserChiefName = annulledByUserChief?.Fullname;

        var output = supplyRequestsDetail.InventoryOutput;
        if (output is not null && output.DeletedAt == null)
        {
            supplyRequestsMapped.ApprovedAt = output.CreatedAt;
            supplyRequestsMapped.InventoryOutputId = output.Id;
            supplyRequestsMapped.InventoryOutputCode = output.Code;
            supplyRequestsMapped.InventoryOutputStatus = output.Status;
            supplyRequestsMapped.DispatchedAt = output.DispatchedAt;

            var returnedList = await _unitOfWork.InventoryReturnItems.Entities
                .AsNoTracking()
                .Where(i =>
                    i.DeletedAt == null &&
                    i.InventoryReturn.DeletedAt == null &&
                    i.InventoryReturn.InventoryOutputId == output.Id &&
                    i.InventoryReturn.Status != InventoryReturnStatus.Rejected &&
                    i.InventoryReturn.Status != InventoryReturnStatus.Annulled)
                .GroupBy(i => i.ProductStockId)
                .Select(g => new { ProductStockId = g.Key, Total = g.Sum(x => x.ReturnedQuantity) })
                .ToListAsync(ct);

            var returnedByStock = returnedList.ToDictionary(x => x.ProductStockId, x => x.Total);

            foreach (var item in supplyRequestsMapped.Items)
            {
                var returned = returnedByStock.GetValueOrDefault(item.ProductStockId, 0m);
                item.ReturnedQuantity = returned;
                item.RemainingReturnableQuantity = Math.Max(0m, item.Amount - returned);
            }

            var isRequesterOrAdmin =
                supplyRequestsDetail.RequestedByUserId == request.UserId ||
                access.Role?.RoleType == RoleType.Administrator;

            supplyRequestsMapped.CanGenerateReturn =
                output.Status == InventoryOutputsStatus.Dispatched &&
                isRequesterOrAdmin &&
                supplyRequestsMapped.Items.Any(i => i.RemainingReturnableQuantity > 0);
        }
        else
        {
            foreach (var item in supplyRequestsMapped.Items)
            {
                item.RemainingReturnableQuantity = item.Amount;
            }
        }

        return supplyRequestsMapped;

    }
}