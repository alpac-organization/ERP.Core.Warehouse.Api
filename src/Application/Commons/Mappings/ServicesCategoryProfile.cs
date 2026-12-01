using AutoMapper;
using ERP.Core.Database.Domain.Entities.Catalogs;
using ERP.Core.Warehouse.Api.Application.Features.ServicesCategories.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.ServicesCategories.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Commons.Mappings
{
    public class ServicesCategoryProfile : Profile
    {
        public ServicesCategoryProfile()
        {
            CreateMap<ServicesCategory, ServicesCategoryDto>()
                .ForMember(dest => dest.ServicesCategoryId, opt => opt.MapFrom(src => src.Id));
        }
    }

    public static class ServicesCategoryMapper
    {
        public static ServicesCategory ToServicesCategoryEntity(this RegisterServicesCategoryCommand command, string code)
        {
            return new ServicesCategory
            {
                Id = Guid.NewGuid(),
                ServiceType = command.ServiceType,
                Code = code,
                Name = command.Name.Trim(),
                Description = string.IsNullOrWhiteSpace(command.Description) ? null : command.Description.Trim(),
                IsActive = true
            };
        }
    }
}
