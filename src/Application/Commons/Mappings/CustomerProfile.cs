using AutoMapper;
using ERP.Core.Database.Domain.Entities.Bases;
using ERP.Core.Database.Domain.Entities.Catalogs;
using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Commons.Mappings
{
    public class CustomerProfile : Profile
    {
        public CustomerProfile()
        {
            CreateMap<Customers, CustomerDto>()
                .ForMember(dest => dest.CustomerId, opt => opt.MapFrom(src => src.Id));

            CreateMap<Customers, CustomerDetail>()
                .ForMember(dest => dest.CustomerId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.AgencyName, opt => opt.MapFrom(src => src.Agencies != null ? src.Agencies.Name : null))
                .ForMember(dest => dest.Attachments, opt => opt.Ignore());

            CreateMap<Customers, CustomerInformation>()
                .ForMember(dest => dest.CustomerId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.Cif, opt => opt.MapFrom(src => src.CIFCode));
        }
    }

    public static class CustomerMapper
    {
        public static Customers ToCustomerEntity(this RegisterCustomerCommand command, Guid companyId, string code)
        {
            return new Customers
            {
                Id = Guid.NewGuid(),
                IsActive = true,
                LegalName = command.LegalName.Trim(),
                CIFCode = code,
                IdentificationNumber = command.IdentificationNumber?.Trim(),
                CustomerType = command.CustomerType,
                IdentificationType = command.IdentificationType,
                CompanyId = companyId,
                AgencyId = command.AgencyId,
                CreditDays = command.CreditDays,
                GraceDays = command.GraceDays,
                Phone = command.Phone?.Trim(),
                Address = command.Address?.Trim(),
                ContactName = string.IsNullOrWhiteSpace(command.ContactName) ? null : command.ContactName.Trim(),
                ContactEmail = string.IsNullOrWhiteSpace(command.ContactEmail) ? null : command.ContactEmail.Trim()
            };
        }
    }
}
