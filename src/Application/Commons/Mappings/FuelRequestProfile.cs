using AutoMapper;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Inventory;
using ERP.Core.Warehouse.Api.Application.Features.FuelRequests.v1.Dtos;

using DbUserProfile = ERP.Core.Database.Domain.Entities.Auth.UserProfile;
using Commands = ERP.Core.Warehouse.Api.Application.Features.FuelRequests.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Commons.Mappings;

public class FuelRequestsProfile : Profile
{
    public FuelRequestsProfile()
    {
        CreateMap<InventoryOutputRequest, GetFuelRequestDto>()
            .ForMember(dest => dest.FuelRequestId, opt => opt.MapFrom(src => src.Id))
            .ForMember(dest => dest.FuelRequestCode, opt => opt.MapFrom(src => src.Code))
            .ForMember(dest => dest.EquipmentCode, opt => opt.MapFrom(src =>
                src.Items.Select(i => i.Equipment != null ? i.Equipment.Code : null).FirstOrDefault()))
            .ForMember(dest => dest.EquipmentBrand, opt => opt.MapFrom(src =>
                src.Items.Select(i => i.Equipment != null ? i.Equipment.Brand : null).FirstOrDefault()))
            .ForMember(dest => dest.EquipmentModel, opt => opt.MapFrom(src =>
                src.Items.Select(i => i.Equipment != null ? i.Equipment.Model : null).FirstOrDefault()))
            .ForMember(dest => dest.RequestedByUserName, opt => opt.MapFrom(src => src.User.Fullname))
            .ForMember(dest => dest.RequestedByUserEmail, opt => opt.MapFrom(src =>
                src.User.Profiles.Where(p => p.IsActive && p.DeletedAt == null).Select(p => p.Email).FirstOrDefault()))
            .ForMember(dest => dest.RequestedByUserPictureUrl, opt => opt.MapFrom(src => src.User.PictureUrl))
            .ForMember(dest => dest.WorkAreaName, opt => opt.MapFrom(src => src.WorkArea != null ? src.WorkArea.WorkAreaName : null))
            .ForMember(dest => dest.CostCenterName, opt => opt.MapFrom(src => src.CostCenter != null ? src.CostCenter.CostCenterName : null));

        CreateMap<InventoryOutputRequest, GetFuelRequestDetailDto>()
            .ForMember(dest => dest.FuelRequestId, opt => opt.MapFrom(src => src.Id))
            .ForMember(dest => dest.FuelRequestCode, opt => opt.MapFrom(src => src.Code))
            .ForMember(dest => dest.EquipmentCode, opt => opt.MapFrom(src =>
                src.Items.Select(i => i.Equipment != null ? i.Equipment.Code : null).FirstOrDefault()))
            .ForMember(dest => dest.EquipmentBrand, opt => opt.MapFrom(src =>
                src.Items.Select(i => i.Equipment != null ? i.Equipment.Brand : null).FirstOrDefault()))
            .ForMember(dest => dest.EquipmentModel, opt => opt.MapFrom(src =>
                src.Items.Select(i => i.Equipment != null ? i.Equipment.Model : null).FirstOrDefault()))
            .ForMember(dest => dest.RequestedByUserName, opt => opt.MapFrom(src => src.User.Fullname))
            .ForMember(dest => dest.RequestedByUserEmail, opt => opt.MapFrom(src =>
                src.User.Profiles.Where(p => p.IsActive && p.DeletedAt == null).Select(p => p.Email).FirstOrDefault()))
            .ForMember(dest => dest.RequestedByUserPictureUrl, opt => opt.MapFrom(src => src.User.PictureUrl))
            .ForMember(dest => dest.WorkAreaInformation, opt => opt.MapFrom(src => src.WorkArea))
            .ForMember(dest => dest.CostCenterInformation, opt => opt.MapFrom(src => src.CostCenter))
            .ForMember(dest => dest.EquipmentInformation, opt => opt.MapFrom(src =>
                src.Items.Select(i => i.Equipment).FirstOrDefault()))
            .ForMember(dest => dest.CustomerInformation, opt => opt.MapFrom(src => src.Customer))
            .ForMember(dest => dest.ProductStockId, opt => opt.MapFrom(src =>
                src.Items.Select(i => i.ProductStockId).FirstOrDefault()))
            .ForMember(dest => dest.ProductStockName, opt => opt.MapFrom(src =>
                src.Items.Select(i => i.ProductStock != null && i.ProductStock.Product != null ? i.ProductStock.Product.ProductName : null).FirstOrDefault()))
            .ForMember(dest => dest.UnitMeasureSymbol, opt => opt.MapFrom(src =>
                src.Items.Select(i => i.ProductStock != null && i.ProductStock.Product != null && i.ProductStock.Product.UnitMeasure != null ? i.ProductStock.Product.UnitMeasure.Symbol : null).FirstOrDefault()))
            .ForMember(dest => dest.RequestedQuantity, opt => opt.MapFrom(src =>
                src.Items.Select(i => i.RequestedQuantity).FirstOrDefault()))
            .ForMember(dest => dest.RequestedQuantityLitters, opt => opt.MapFrom(src =>
                src.Items.Select(i => i.RequestedQuantity * 3.78541m).FirstOrDefault()))
            .ForMember(dest => dest.Mileage, opt => opt.MapFrom(src =>
                src.Items.Select(i => i.MileageKm).FirstOrDefault()))
            .ForMember(dest => dest.EngineHours, opt => opt.MapFrom(src =>
                src.Items.Select(i => i.EngineHours).FirstOrDefault()))
            .ForMember(dest => dest.BranchInformation, opt => opt.MapFrom(src => src.Branch))
            .ForMember(dest => dest.WarehouseInformation, opt => opt.MapFrom(src => src.Warehouse))
            .ForMember(dest => dest.ApprovedByUserChiefName, opt => opt.Ignore())
            .ForMember(dest => dest.AnnulledByUserChiefName, opt => opt.Ignore())
            .ForMember(dest => dest.PreviousMileage, opt => opt.Ignore())
            .ForMember(dest => dest.PreviousEngineHours, opt => opt.Ignore());
    }
}

public static class FuelRequestMapper
{
    public static InventoryOutputRequest ToFuelRequestEntity(
        this Commands.RegisterFuelRequestsCommand request,
        DbUserProfile userProfile,
        string code)
    {
        var id = Guid.NewGuid();
        return new()
        {
            Id = id,
            Code = code,
            RequestType = OutputRequestType.Fuel,
            ReasonUse = ReasonUse.Operation,
            Justification = request.Justification,
            OutflowStatus = OutflowStatus.PendingReview,
            WorkAreaId = userProfile.AreaId,
            CostCenterId = userProfile.CostCenterId,
            BranchId = userProfile.BranchId,
            WarehouseId = request.WarehouseId,
            RequestedByUserId = userProfile.UserId,
            CustomerId = request.CustomerId,
            Items =
            [
                new InventoryOutputRequestItem
                {
                    Id = Guid.NewGuid(),
                    InventoryOutputRequestId = id,
                    ProductStockId = request.ProductStockId,
                    EquipmentId = request.EquipmentId,
                    RequestedQuantity = request.RequestedQuantity,
                    MileageKm = request.Mileage,
                    EngineHours = request.EngineHours,
                    IsActive = true
                }
            ]
        };
    }
}
