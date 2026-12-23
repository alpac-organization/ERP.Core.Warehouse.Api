using AutoMapper;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Operations;
using ERP.Core.Warehouse.Api.Application.Features.OperationalOrders.v1.Dtos;

using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Dtos.Operational;
using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Dtos.Warehouse;
using Command = ERP.Core.Warehouse.Api.Application.Features.ReceptionEntrance.v1.Commands.CreateReceptionEntranceCommand;

namespace ERP.Core.Warehouse.Api.Application.Commons.Mappings
{
    public class OperationalOrderProfile : Profile
    {
        public OperationalOrderProfile()
        {
            CreateMap<OperationalOrderConsignee, ConsigneeDetailDto>()
                .ForMember(dest => dest.OperationalOrderConsigneeId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.CustomerName, opt => opt.MapFrom(src => src.Customer != null ? src.Customer.LegalName : null))
                .ForMember(dest => dest.CustomerCif, opt => opt.MapFrom(src => src.Customer != null ? src.Customer.CIFCode : null))
                .ForMember(dest => dest.Customer, opt => opt.MapFrom(src => src.Customer));

            CreateMap<OperationalOrder, OperationalOrderDto>()
                .ForMember(dest => dest.OperationOrderId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.ReceptionCode, opt => opt.MapFrom(src => src.Reception.ReceptionCode))
                .ForMember(dest => dest.ConsigneesCount, opt => opt.MapFrom(src => src.Consignees.Count(c => c.DeletedAt == null)));

            CreateMap<OperationalOrder, OperationalOrderInformation>()
                .ForPath(dest => dest.OperationalOrderId, opt => opt.MapFrom(src => src.Id));

            CreateMap<OperationalOrder, OperationalOrderDetailsDto>()
                .IncludeBase<OperationalOrder, OperationalOrderDto>()
                .ForPath(dest => dest.ReceptionEntranceInformation, opt => opt.MapFrom(src => src.Reception))
                .ForMember(dest => dest.Consignees, opt => opt.MapFrom(src => src.Consignees.Where(c => c.DeletedAt == null)))
                .ForMember(dest => dest.AgencyName, opt => opt.MapFrom(src => src.Agency != null ? src.Agency.Name : null))
                .ForMember(dest => dest.CostCenterInformation, opt => opt.MapFrom(src => src.CostCenter));
        }
    }

    public static class OperationalOrderMapper
    {
        public static OperationalOrder ToOperationalOrderEntity(this Command command, Guid costCenterId)
        {
            bool IsConsolidated = command.GeneralInformation.DucatNumbers.Count > 1;

            return new()
            {
                Id = Guid.NewGuid(),
                IsConsolidated = IsConsolidated,
                CostCenterId = costCenterId,
                Status = OperationalOrderStatus.PendingDocument,
                CompanyId = command.CompanyId,
                DocumentType = command.GeneralInformation.DocumentType,
            };
        }
    }
}