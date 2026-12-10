using AutoMapper;
using ERP.Core.Database.Domain.Entities.Bases;
using ERP.Core.Database.Domain.Entities.Catalogs;
using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Commands;
using ERP.Core.Warehouse.Api.Application.Helpers.Customers;

namespace ERP.Core.Warehouse.Api.Application.Commons.Mappings
{
    public class CustomerProfile : Profile
    {
        public const string UserNamesItemKey = "UserNames";

        public CustomerProfile()
        {
            CreateMap<Customers, CustomerDto>()
                .ForMember(dest => dest.CustomerId, opt => opt.MapFrom(src => src.Id));

            CreateMap<CustomerContact, CustomerContactDto>();
            CreateMap<CustomerContactPhone, CustomerContactPhoneDto>();
            CreateMap<CustomerContactEmail, CustomerContactEmailDto>();

            CreateMap<CustomerCostCenter, CustomerCostCenterDto>()
                .ForMember(dest => dest.CostCenterCode, opt => opt.MapFrom(src => src.CostCenter != null ? src.CostCenter.CostCenterCode : null))
                .ForMember(dest => dest.CostCenterName, opt => opt.MapFrom(src => src.CostCenter != null ? src.CostCenter.CostCenterName : null));

            CreateMap<CustomerAttachment, CustomerAttachmentDto>()
                .ForMember(dest => dest.UploadedByUserName, opt => opt.MapFrom((src, dest, member, context) => ResolveUserName(src, context)));

            CreateMap<Customers, CustomerDetail>()
                .ForMember(dest => dest.CustomerId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.AgencyName, opt => opt.MapFrom(src => src.Agencies != null ? src.Agencies.Name : null))
                .ForMember(dest => dest.Contacts, opt => opt.MapFrom(src => CustomerContactHelper.Deserialize(src.Contacts)))
                .ForMember(dest => dest.CostCenters, opt => opt.MapFrom(src => src.CustomerCostCenters
                    .Where(cc => cc.CostCenter != null && cc.CostCenter.DeletedAt == null)))
                .ForMember(dest => dest.Attachments, opt => opt.MapFrom(src => CustomerAttachmentHelper.Deserialize(src.Attachments)));

            CreateMap<Customers, CustomerInformation>()
                .ForMember(dest => dest.CustomerId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.Cif, opt => opt.MapFrom(src => src.CIFCode));
        }

        private static string? ResolveUserName(CustomerAttachment attachment, ResolutionContext context)
        {
            if (context.Items.TryGetValue(UserNamesItemKey, out var value)
                && value is IReadOnlyDictionary<Guid, string?> names
                && names.TryGetValue(attachment.UploadedByUserId, out var name))
            {
                return name;
            }

            return null;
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
