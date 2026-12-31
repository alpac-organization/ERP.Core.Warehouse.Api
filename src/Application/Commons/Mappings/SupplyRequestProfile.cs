using AutoMapper;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Inventory;

using ERP.Core.Warehouse.Api.Application.Features.SupplyRequests.v1.Dtos;

using DbUserProfile = ERP.Core.Database.Domain.Entities.Auth.UserProfile;
using Commands = ERP.Core.Warehouse.Api.Application.Features.SupplyRequests.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Commons.Mappings;

public class SupplyRequestsProfile : Profile
{
    public SupplyRequestsProfile()
    {
        CreateMap<InventoryOutputRequest, GetSupplyRequestDto>()
            .ForMember(dest => dest.SupplyRequestId, opt => opt.MapFrom(src => src.Id))
            .ForMember(dest => dest.SupplyRequestCode, opt => opt.MapFrom(src => src.Code))
            .ForMember(dest => dest.PoCode, opt => opt.MapFrom(_ => (string?)null))
            .ForMember(dest => dest.RequestedByUserName, opt => opt.MapFrom(src => src.User.Fullname))
            .ForMember(dest => dest.RequestedByUserEmail, opt => opt.MapFrom(src =>
                src.User.Profiles.Where(p => p.IsActive && p.DeletedAt == null).Select(p => p.Email).FirstOrDefault()))
            .ForMember(dest => dest.RequestedByUserPictureUrl, opt => opt.MapFrom(src => src.User.PictureUrl))
            .ForMember(dest => dest.WorkAreaName, opt => opt.MapFrom(src => src.WorkArea.WorkAreaName))
            .ForMember(dest => dest.CostCenterName, opt => opt.MapFrom(src => src.CostCenter != null ? src.CostCenter.CostCenterName : null))
            .ForMember(dest => dest.ItemsCount, opt => opt.MapFrom(src => src.Items.Count))
            .ForMember(dest => dest.WarehouseCode, opt => opt.MapFrom(src => src.Warehouse != null ? src.Warehouse.Code : null))
            .ForMember(dest => dest.ReasonUse, opt => opt.MapFrom(src => src.ReasonUse));

        CreateMap<InventoryOutputRequest, GetSupplyRequestDetailDto>()
            .ForMember(dest => dest.SupplyRequestId, opt => opt.MapFrom(src => src.Id))
            .ForMember(dest => dest.SupplyRequestCode, opt => opt.MapFrom(src => src.Code))
            .ForMember(dest => dest.PoCode, opt => opt.MapFrom(_ => (string?)null))
            .ForMember(dest => dest.ReasonUse, opt => opt.MapFrom(src => src.ReasonUse))
            .ForMember(dest => dest.WorkAreaInformation, opt => opt.MapFrom(src => src.WorkArea))
            .ForMember(dest => dest.RequestedByUserName, opt => opt.MapFrom(src => src.User.Fullname))
            .ForMember(dest => dest.RequestedByUserEmail, opt => opt.MapFrom(src =>
                src.User.Profiles.Where(p => p.IsActive && p.DeletedAt == null).Select(p => p.Email).FirstOrDefault()))
            .ForMember(dest => dest.RequestedByUserPictureUrl, opt => opt.MapFrom(src => src.User.PictureUrl))
            .ForMember(dest => dest.CostCenterInformation, opt => opt.MapFrom(src => src.CostCenter))
            .ForMember(dest => dest.BranchInformation, opt => opt.MapFrom(src => src.Branch))
            .ForMember(dest => dest.WarehouseInformation, opt => opt.MapFrom(src => src.Warehouse))
            .ForMember(dest => dest.ApprovedByUserChiefName, opt => opt.Ignore())
            .ForMember(dest => dest.AnnulledByUserChiefName, opt => opt.Ignore())
            .ForMember(dest => dest.OperationalOrderInformation, opt => opt.Ignore())
            .ForMember(dest => dest.Items, opt => opt.MapFrom(src => src.Items))
            .ForMember(dest => dest.EquipmentInformation, opt => opt.MapFrom(src =>
                src.Items.Select(i => i.Equipment).FirstOrDefault(e => e != null)))
            .ForMember(dest => dest.CustomerInformation, opt => opt.MapFrom(src => src.Customer));

        CreateMap<InventoryOutputRequestItem, ItemDetail>()
            .ForMember(dest => dest.SupplyRequestItemId, opt => opt.MapFrom(src => src.Id))
            .ForMember(dest => dest.Amount, opt => opt.MapFrom(src => src.RequestedQuantity))
            .ForMember(dest => dest.ProductStockName, opt => opt.MapFrom(src => src.ProductStock.Product.ProductName))
            .ForMember(dest => dest.ProductCode, opt => opt.MapFrom(src => src.ProductStock.Product.Code))
            .ForMember(dest => dest.UnitMeasureSymbol, opt => opt.MapFrom(src =>
                src.ProductStock != null && src.ProductStock.Product != null && src.ProductStock.Product.UnitMeasure != null
                    ? src.ProductStock.Product.UnitMeasure.Symbol
                    : null))
            .ForMember(dest => dest.UnitMeasureName, opt => opt.MapFrom(src =>
                src.ProductStock != null && src.ProductStock.Product != null && src.ProductStock.Product.UnitMeasure != null
                    ? src.ProductStock.Product.UnitMeasure.Name
                    : null))
            .ForMember(dest => dest.CostCenterName, opt => opt.MapFrom(src =>
                src.ProductStock != null && src.ProductStock.CostCenter != null
                    ? src.ProductStock.CostCenter.CostCenterName
                    : null))
            .ForMember(dest => dest.Status, opt => opt.MapFrom(src => src.ProductStock.Status))
            .ForMember(dest => dest.EquipmentInformation, opt => opt.MapFrom(src => src.Equipment))
            .ForMember(dest => dest.MileageKm, opt => opt.MapFrom(src => src.MileageKm))
            .ForMember(dest => dest.EngineHours, opt => opt.MapFrom(src => src.EngineHours));
    }
}

public static class SupplyRequestMapper
{
    public static InventoryOutputRequest ToSupplyRequestEntity(
        this Commands.RegisterSupplyRequestsCommad request, DbUserProfile userProfile, string code,
        Guid warehouseId)
    {
        var id = Guid.NewGuid();
        return new()
        {
            Id = id,
            Code = code,
            RequestType = OutputRequestType.Supply,
            ReasonUse = request.ReasonUse,
            Justification = request.Justification,
            OutflowStatus = OutflowStatus.PendingReview,
            WorkAreaId = userProfile.AreaId,
            CostCenterId = userProfile.CostCenterId,
            BranchId = userProfile.BranchId,
            WarehouseId = warehouseId,
            RequestedByUserId = userProfile.UserId,
            Items = [.. request.Items.Select(item => item.ToSupplyRequestItemEntity(id))]
        };
    }

    public static InventoryOutputRequest ToSupplyRequestManualEntity(
        this Commands.RegisterSupplyRequestManualCommand request, DbUserProfile userProfile, string code)
    {
        var id = Guid.NewGuid();
        return new()
        {
            Id = id,
            Code = code,
            RequestType = OutputRequestType.Supply,
            ReasonUse = request.ReasonUse,
            Justification = request.Justification,
            OutflowStatus = OutflowStatus.PendingReview,
            WorkAreaId = userProfile.AreaId,
            CostCenterId = userProfile.CostCenterId,
            BranchId = userProfile.BranchId,
            WarehouseId = request.WarehouseId,
            RequestedByUserId = userProfile.UserId,
            CustomerId = request.CustomerId,
            DucaOrTransportOrder = request.DucaOrTransportOrder,
            Items = [.. request.Items.Select(item => item.ToSupplyRequestItemEntity(id, request.EquipmentId))]
        };
    }

    public static InventoryOutputRequestItem ToSupplyRequestItemEntity(
        this Commands.RegisterSupplyRequestItem command, Guid inventoryOutputRequestId, Guid? fallbackEquipmentId = null)
    {
        return new()
        {
            Id = Guid.NewGuid(),
            IsActive = true,
            ProductStockId = command.ProductStockId,
            RequestedQuantity = command.Amount,
            EquipmentId = command.EquipmentId ?? fallbackEquipmentId,
            MileageKm = command.MileageKm,
            EngineHours = command.EngineHours,
            InventoryOutputRequestId = inventoryOutputRequestId
        };
    }
}
