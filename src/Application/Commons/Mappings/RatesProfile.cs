using AutoMapper;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Catalogs;
using ERP.Core.Warehouse.Api.Application.Features.Rates.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Commons.Mappings
{
    public class RatesProfile : Profile
    {
        public RatesProfile()
        {
            CreateMap<Rate, RateDto>()
                .ForMember(dest => dest.RateId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.ServicesCategoryId, opt => opt.MapFrom(src => src.ChargeItem.ServicesCategoryId))
                .ForMember(dest => dest.ServicesCategoryName, opt => opt.MapFrom(src => src.ChargeItem.ServicesCategory.Name))
                .ForMember(dest => dest.ChargeItemId, opt => opt.MapFrom(src => src.ChargeItemId))
                .ForMember(dest => dest.ChargeItemName, opt => opt.MapFrom(src => src.ChargeItem.Name))
                .ForMember(dest => dest.ChargeItemCode, opt => opt.MapFrom(src => src.ChargeItem.Code))
                .ForMember(dest => dest.WarehouseId, opt => opt.MapFrom(src => src.WarehouseId))
                .ForMember(dest => dest.WarehouseName, opt => opt.MapFrom(src => src.Warehouse != null ? src.Warehouse.Code : null))
                .ForMember(dest => dest.MerchandiseId, opt => opt.MapFrom(src => src.MerchandiseId))
                .ForMember(dest => dest.MerchandiseName, opt => opt.MapFrom(src => src.Merchandise != null ? src.Merchandise.Name : null))
                .ForMember(dest => dest.MerchandisePresentationId, opt => opt.MapFrom(src => src.MerchandisePresentationId))
                .ForMember(dest => dest.MerchandisePresentationName, opt => opt.MapFrom(src => src.MerchandisePresentation != null ? src.MerchandisePresentation.Name : null))
                .ForMember(dest => dest.CreatedByUserName,
                    opt => opt.MapFrom((src, _, _, ctx) =>
                        ctx.Items.TryGetValue("Creators", out var value)
                        && value is IReadOnlyDictionary<Guid, string?> creators
                        && creators.TryGetValue(src.CreatedByUserId, out var name)
                            ? name
                            : null));
        }
    }

    public static class RatesMapper
    {
        public static Rate ToRateEntity(
            this RateRegistrationItem item,
            Guid? customerId,
            DateTime validFrom,
            Guid createdByUserId,
            DateTime createdAt,
            decimal? usdAmount,
            decimal? nioAmount)
        {
            return new Rate
            {
                Id = Guid.NewGuid(),
                IsActive = true,
                CustomerId = customerId,
                ChargeItemId = item.ChargeItemId,
                SourceRateId = item.SourceRateId,
                ValidFrom = validFrom,
                ValidTo = item.ValidTo,
                UsdAmount = usdAmount,
                NioAmount = nioAmount,
                PercentageValue = item.PercentageValue,
                WarehouseId = item.WarehouseId,
                MerchandiseId = item.MerchandiseId,
                MerchandisePresentationId = item.MerchandisePresentationId,
                RateType = item.RateType,
                ValorType = item.ValorType,
                BillingPeriod = item.BillingPeriod,
                CreatedByUserId = createdByUserId,
                ApprovedByUserId = createdByUserId,
                ApprovedAt = createdAt,
                CreatedAt = createdAt
            };
        }

        public static RateKey GetRateKey(RateRegistrationItem item, bool isCustomer) =>
            GetRateKey(item.ChargeItemId, item.RateType, item.ValorType, item.MerchandisePresentationId, isCustomer);

        public static RateKey GetRateKey(
            Guid chargeItemId,
            RateType rateType,
            ValorRateType valorType,
            Guid? merchandisePresentationId,
            bool isCustomer)
        {
            if (!isCustomer)
                return new RateKey(chargeItemId, rateType, valorType, merchandisePresentationId);

            return merchandisePresentationId.HasValue
                ? new RateKey(chargeItemId, null, null, merchandisePresentationId)
                : new RateKey(chargeItemId, rateType, null, null);
        }
    }
}
