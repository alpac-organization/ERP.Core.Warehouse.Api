using AutoMapper;
using ERP.Core.Database.Domain.Entities.Catalogs;
using ERP.Core.Warehouse.Api.Application.Features.ChargeItems.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.ChargeItems.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Commons.Mappings
{
    public class ChargeItemProfile : Profile
    {
        public ChargeItemProfile()
        {
            CreateMap<ChargeItem, ChargeItemDto>()
                .ForMember(dest => dest.ChargeItemId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.ServicesCategoryCode, opt => opt.MapFrom(src => src.ServicesCategory.Code))
                .ForMember(dest => dest.ServicesCategoryName, opt => opt.MapFrom(src => src.ServicesCategory.Name))
                .ForMember(dest => dest.ChargeItemCode, opt => opt.MapFrom(src => src.Code))
                .ForMember(dest => dest.ChargeItemName, opt => opt.MapFrom(src => src.Name));
        }
    }

    public static class ChargeItemMapper
    {
        public static ChargeItem ToChargeItemEntity(this RegisterChargeItemCommand command, Guid servicesCategoryId, string code)
        {
            return new ChargeItem
            {
                Id = Guid.NewGuid(),
                ServicesCategoryId = servicesCategoryId,
                Code = code,
                Name = command.Name.Trim(),
                Description = string.IsNullOrWhiteSpace(command.Description) ? null : command.Description.Trim(),
                IsActive = true
            };
        }
    }
}
