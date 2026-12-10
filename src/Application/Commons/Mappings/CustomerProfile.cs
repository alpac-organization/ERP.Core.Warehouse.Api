using AutoMapper;
using ERP.Core.Database.Domain.Entities.Bases;
using ERP.Core.Database.Domain.Entities.Catalogs;
using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Commands;
using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Helpers;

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
                .ForMember(dest => dest.Contacts, opt => opt.Ignore())
                .ForMember(dest => dest.CostCenters, opt => opt.Ignore())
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
            var customer = new Customers
            {
                Id = Guid.NewGuid(),
                IsActive = true,
                LegalName = command.LegalName.Trim(),
                TradeName = command.TradeName?.Trim() ?? string.Empty,
                CIFCode = code,
                IdentificationNumber = command.IdentificationNumber?.Trim(),
                CustomerType = command.CustomerType,
                IdentificationType = command.IdentificationType,
                TaxRegime = command.TaxRegime,
                CompanyId = companyId,
                AgencyId = command.AgencyId,
                CreditDays = command.CreditDays,
                GraceDays = command.GraceDays,
                Address = command.Address?.Trim(),
                Contacts = CustomerContactHelper.Serialize(command.Contacts)
            };

            var costCenterIds = command.CostCenterIds?
                .Where(id => id != Guid.Empty)
                .Distinct()
                .ToList() ?? [];

            foreach (var costCenterId in costCenterIds)
            {
                customer.CustomerCostCenters.Add(new CustomerCostCenter
                {
                    Id = Guid.NewGuid(),
                    CustomerId = customer.Id,
                    CostCenterId = costCenterId
                });
            }

            return customer;
        }
    }
}
