using AutoMapper;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Bases;
using ERP.Core.Database.Domain.Entities.Catalogs;
using ERP.Core.Warehouse.Api.Application.Features.Equipments.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.Equipments.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Commons.Mappings
{
    public class EquipmentProfile : Profile
    {
        public EquipmentProfile()
        {
            CreateMap<EquipmentFuelType, EquipmentFuelTypeDto>();

            CreateMap<Equipment, EquipmentDto>()
                .ForMember(dest => dest.EquipmentId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.EquipmentBrand, opt => opt.MapFrom(src => src.Brand))
                .ForMember(dest => dest.EquipmentModel, opt => opt.MapFrom(src => src.Model))
                .ForMember(dest => dest.EquipmentCode, opt => opt.MapFrom(src => src.Code))
                .ForMember(dest => dest.EquipmentColor, opt => opt.MapFrom(src => src.Color))
                .ForMember(dest => dest.EquipmentTypeCode, opt => opt.MapFrom(src => src.EquipmentType != null ? src.EquipmentType.Code : string.Empty))
                .ForMember(dest => dest.EquipmentTypeName, opt => opt.MapFrom(src => src.EquipmentType != null ? src.EquipmentType.Name : string.Empty))
                .ForMember(dest => dest.RequiresPlate, opt => opt.MapFrom(src => src.EquipmentType != null && src.EquipmentType.RequiresPlate))
                .ForMember(dest => dest.TracksOdometer, opt => opt.MapFrom(src => src.EquipmentType != null && src.EquipmentType.TracksOdometer))
                .ForMember(dest => dest.TracksHourmeter, opt => opt.MapFrom(src => src.EquipmentType != null && src.EquipmentType.TracksHourmeter))
                .ForMember(dest => dest.FuelTypes, opt => opt.MapFrom(src =>
                    src.FuelTypes
                        .OrderByDescending(f => f.IsPrimary)
                        .ThenBy(f => f.FuelType)))
                .ForMember(dest => dest.BranchId, opt => opt.MapFrom(src => src.BranchId))
                .ForMember(dest => dest.BranchCode, opt => opt.MapFrom(src => src.Branch != null ? src.Branch.BranchCode : string.Empty))
                .ForMember(dest => dest.BranchName, opt => opt.MapFrom(src => src.Branch != null ? src.Branch.BranchName : string.Empty))
                .ForMember(dest => dest.CreatedByUserName, opt => opt.MapFrom(src => src.CreatedByUser != null ? src.CreatedByUser.Fullname : null))
                .ForMember(dest => dest.UpdatedByUserName, opt => opt.MapFrom(src => src.User != null ? src.User.Fullname : null));

            CreateMap<Equipment, EquipmentInformation>()
                .ForMember(dest => dest.EquipmentTypeName, opt => opt.MapFrom(src => src.EquipmentType != null ? src.EquipmentType.Name : null))
                .ForMember(dest => dest.FuelTypes, opt => opt.MapFrom(src =>
                    src.FuelTypes
                        .OrderByDescending(f => f.IsPrimary)
                        .Select(f => f.FuelType)
                        .ToList()));
        }

        public static Equipment ToEquipmentEntity(EquipmentCommand request, Guid branchId, Guid createdByUserId)
        {
            var equipmentId = Guid.NewGuid();
            var distinctFuels = request.FuelTypes.Distinct().ToList();

            return new Equipment
            {
                Id                 = equipmentId,
                BranchId           = branchId,
                EquipmentTypeId    = request.EquipmentTypeId,
                Brand              = request.Brand.Trim(),
                Code               = request.Code.Trim(),
                Year               = request.Year,
                Model              = request.Model.Trim(),
                SerialNumber       = request.SerialNumber.Trim(),
                LicensePlate       = string.IsNullOrWhiteSpace(request.LicensePlate) ? null : request.LicensePlate.Trim(),
                Color              = string.IsNullOrWhiteSpace(request.Color) ? null : request.Color.Trim(),
                TankCapacityLiters = request.TankCapacityLiters,
                Status             = EquipmentStatus.Available,
                CreatedByUserId    = createdByUserId,
                FuelTypes          = distinctFuels
                    .Select((fuel, index) => new EquipmentFuelType
                    {
                        EquipmentId = equipmentId,
                        FuelType    = fuel,
                        IsPrimary   = index == 0
                    })
                    .ToList()
            };
        }

        public static void ApplyPatch(Equipment entity, PatchEquipmentCommand request)
        {
            if (request.BranchId.HasValue) entity.BranchId = request.BranchId.Value;
            if (request.EquipmentTypeId.HasValue) entity.EquipmentTypeId = request.EquipmentTypeId.Value;
            if (request.Brand is not null) entity.Brand = request.Brand.Trim();
            if (request.Code is not null) entity.Code = request.Code.Trim();
            if (request.Year.HasValue) entity.Year = request.Year.Value;
            if (request.Model is not null) entity.Model = request.Model.Trim();
            if (request.SerialNumber is not null) entity.SerialNumber = request.SerialNumber.Trim();
            if (request.LicensePlate is not null)
                entity.LicensePlate = string.IsNullOrWhiteSpace(request.LicensePlate) ? null : request.LicensePlate.Trim();
            if (request.Color is not null)
                entity.Color = string.IsNullOrWhiteSpace(request.Color) ? null : request.Color.Trim();
            if (request.TankCapacityLiters.HasValue) entity.TankCapacityLiters = request.TankCapacityLiters.Value;
            if (request.Status.HasValue) entity.Status = request.Status.Value;

            if (request.FuelTypes is not null)
            {
                var distinctFuels = request.FuelTypes.Distinct().ToList();
                entity.FuelTypes.Clear();
                for (var i = 0; i < distinctFuels.Count; i++)
                {
                    entity.FuelTypes.Add(new EquipmentFuelType
                    {
                        EquipmentId = entity.Id,
                        FuelType    = distinctFuels[i],
                        IsPrimary   = i == 0
                    });
                }
            }
        }
    }
}