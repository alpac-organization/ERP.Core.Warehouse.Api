using AutoMapper;

using ERP.Core.Database.Domain.Entities.Catalogs;
using ERP.Core.Warehouse.Api.Application.Features.Rates.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Commons.Mappings
{
    public class RatesProfile : Profile
    {
        public RatesProfile()
        {
            CreateMap<RateItemInput, Rate>()
                .ConstructUsing(_ => new Rate
                {
                    Id = Guid.NewGuid(),
                    IsActive = true
                })
                .ForMember(dest => dest.CustomerId, opt => opt.Ignore())
                .ForMember(dest => dest.ValidFrom, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedByUserId, opt => opt.Ignore());

            CreateMap<Rate, RateDto>()
                .ForMember(dest => dest.RateId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.ServicesCategoryId, opt => opt.MapFrom(src => src.ChargeItem.ServicesCategoryId))
                .ForMember(dest => dest.ServicesCategoryName, opt => opt.MapFrom(src => src.ChargeItem.ServicesCategory.Name))
                .ForMember(dest => dest.ChargeItemId, opt => opt.MapFrom(src => src.ChargeItemId))
                .ForMember(dest => dest.ChargeItemName, opt => opt.MapFrom(src => src.ChargeItem.Name))
                .ForMember(dest => dest.ChargeItemCode, opt => opt.MapFrom(src => src.ChargeItem.Code))
                .ForMember(dest => dest.ProductPresentationId, opt => opt.MapFrom(src => src.ProductPresentationId))
                .ForMember(dest => dest.ProductPresentationName, opt => opt.MapFrom(src => src.ProductPresentation != null ? src.ProductPresentation.Name : null))
                .ForMember(dest => dest.CreatedByUserName, opt => opt.Ignore());
        }
    }
}
