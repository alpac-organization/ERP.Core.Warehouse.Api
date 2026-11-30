using AutoMapper;
using ERP.Core.Database.Domain.Entities.Catalogs;
using ERP.Core.Warehouse.Api.Application.Features.Consignees.v1.Commands;
using ERP.Core.Warehouse.Api.Application.Features.Consignees.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Commons.Mappings
{
    public class ConsigneeProfile : Profile
    {
        public ConsigneeProfile()
        {
            CreateMap<Consignees, ConsigneeDto>()
                .ForMember(dest => dest.ConsigneeId, opt => opt.MapFrom(src => src.Id));
        }
    }

    public static class ConsigneeMapper
    {
        public static Consignees ToConsigneeEntity(this RegisterConsigneeCommand command, string name)
        {
            return new Consignees
            {
                Id = Guid.NewGuid(),
                Name = name
            };
        }
    }
}
