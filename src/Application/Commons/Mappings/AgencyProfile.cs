using AutoMapper;
using ERP.Core.Database.Domain.Entities.Catalogs;
using ERP.Core.Warehouse.Api.Application.Features.Agencies.v1.Commands;
using ERP.Core.Warehouse.Api.Application.Features.Agencies.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Commons.Mappings
{
    public class AgencyProfile : Profile
    {
        public AgencyProfile()
        {
            CreateMap<Agencies, AgencyDto>()
                .ForMember(dest => dest.AgencyId, opt => opt.MapFrom(src => src.Id));
        }
    }

    public static class AgencyMapper
    {
        public static Agencies ToAgencyEntity(this RegisterAgencyCommand command, string name)
        {
            return new Agencies
            {
                Id = Guid.NewGuid(),
                Name = name
            };
        }
    }
}
