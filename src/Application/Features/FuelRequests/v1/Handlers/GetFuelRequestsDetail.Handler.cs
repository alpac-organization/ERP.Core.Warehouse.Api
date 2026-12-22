using AutoMapper;
using Microsoft.EntityFrameworkCore;

using ERP.Core.Application.Commons.Interfaces;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Application.Commons.Interfaces.Bases;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

using ERP.Core.Warehouse.Api.Application.Features.FuelRequests.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.FuelRequests.v1.Queries;
using ERP.Core.Warehouse.Api.Application.Helpers.Inventory;

namespace ERP.Core.Warehouse.Api.Application.Features.FuelRequests.v1.Handlers;

public class GetFuelRequestsDetailHandler(IUnitOfWork unitOfWork, IErrorManager errorManager, IMapper mapper)
    : BaseValidatorHandler<GetFuelRequestsDetailQuery, GetFuelRequestDetailDto>(unitOfWork, errorManager)
{
    public override async Task<GetFuelRequestDetailDto> Handle(GetFuelRequestsDetailQuery request, CancellationToken ct)
    {
        var access = await ValidateAccessAsync(request.UserId, request.CompanyId, request.ModuleCode, ct);
        if (!access.IsSuccess) return access.ErrorResponse!;

        var fuelRequestDetail = await _unitOfWork.FuelRequests.Entities
            .Include(fr => fr.User)
            .Include(fr => fr.WorkArea)
            .Include(fr => fr.CostCenter)
            .Include(fr => fr.Branch)
            .Include(fr => fr.Warehouse)
            .Include(fr => fr.Equipment)
                .ThenInclude(e => e.EquipmentType)
            .Include(fr => fr.Equipment)
                .ThenInclude(e => e.FuelTypes)
            .Include(fr => fr.ProductStock)
                .ThenInclude(ps => ps.Product)
            .Include(fr => fr.UnitMeasure)
            .Include(fr => fr.Customer)
            .Include(fr => fr.InventoryOutput)
            .Where(fr => fr.Id == request.FuelRequestId && fr.DeletedAt == null)
            .FirstOrDefaultAsync(ct);

        if (fuelRequestDetail is null) return _errorManager.ThrowBadRequest<GetFuelRequestDetailDto>(
            "La solicitud de combustible no existe",
            "ERP:FUEL_REQUEST_NOT_FOUND");

        var (previousMileage, previousEngineHours) = await FuelRequestSharedHelper.GetPreviousFuelRequestReadingsAsync(
            _unitOfWork, fuelRequestDetail.EquipmentId, fuelRequestDetail.Id, fuelRequestDetail.CreatedAt, ct);

        var approvedByUserChief = fuelRequestDetail.ApprovedByUserChiefId.HasValue
            ? await _unitOfWork.Users.Entities
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == fuelRequestDetail.ApprovedByUserChiefId.Value, ct)
            : null;

        var annulledByUserChief = fuelRequestDetail.AnnulledByUserChiefId.HasValue
            ? await _unitOfWork.Users.Entities
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == fuelRequestDetail.AnnulledByUserChiefId.Value, ct)
            : null;

        var fuelRequestMapped = mapper.Map<GetFuelRequestDetailDto>(fuelRequestDetail);

        fuelRequestMapped.ApprovedByUserChiefName = approvedByUserChief?.Fullname;
        fuelRequestMapped.AnnulledByUserChiefName = annulledByUserChief?.Fullname;

        fuelRequestMapped.PreviousMileage = previousMileage;
        fuelRequestMapped.PreviousEngineHours = previousEngineHours;

        var output = fuelRequestDetail.InventoryOutput;
        if (output is not null && output.DeletedAt == null)
        {
            fuelRequestMapped.InventoryOutputId = output.Id;
            fuelRequestMapped.InventoryOutputCode = output.Code;
            fuelRequestMapped.InventoryOutputStatus = output.Status;
            fuelRequestMapped.DispatchedAt = output.DispatchedAt;

            var returnedQty = await _unitOfWork.InventoryReturnItems.Entities
                .AsNoTracking()
                .Where(i =>
                    i.DeletedAt == null &&
                    i.ProductStockId == fuelRequestDetail.ProductStockId &&
                    i.InventoryReturn.DeletedAt == null &&
                    i.InventoryReturn.InventoryOutputId == output.Id &&
                    i.InventoryReturn.Status != InventoryReturnStatus.Rejected &&
                    i.InventoryReturn.Status != InventoryReturnStatus.Annulled)
                .SumAsync(i => (decimal?)i.ReturnedQuantity, ct) ?? 0m;

            fuelRequestMapped.ReturnedQuantity = returnedQty;
            fuelRequestMapped.RemainingReturnableQuantity = Math.Max(0m, fuelRequestDetail.RequestedQuantity - returnedQty);

            var isRequesterOrAdmin =
                fuelRequestDetail.RequestedByUserId == request.UserId ||
                access.Role?.RoleType == RoleType.Administrator;

            fuelRequestMapped.CanGenerateReturn =
                output.Status == InventoryOutputsStatus.Dispatched &&
                isRequesterOrAdmin &&
                fuelRequestMapped.RemainingReturnableQuantity > 0;
        }
        else
        {
            fuelRequestMapped.RemainingReturnableQuantity = fuelRequestDetail.RequestedQuantity;
        }

        return fuelRequestMapped;
    }
}