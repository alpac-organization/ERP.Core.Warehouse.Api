using AutoMapper;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Inventory;

using ERP.Core.Warehouse.Api.Application.Features.InventoryOutputs.v1.Dtos;
using Commands = ERP.Core.Warehouse.Api.Application.Features.ReviewSupplyRequest.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Commons.Mappings
{
    public class InventoryOutputProfile : Profile
    {
        public InventoryOutputProfile()
        {
            CreateMap<InventoryOutputs, GetInventoryOutputDto>()
                .ForMember(dest => dest.InventoryOutputId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.OutputCode, opt => opt.MapFrom(src => src.Code))
                .ForMember(dest => dest.RequestCode, opt => opt.MapFrom(src =>
                    src.InventoryOutputRequest != null ? src.InventoryOutputRequest.Code : null))
                .ForMember(dest => dest.RequestType, opt => opt.MapFrom(src =>
                    src.InventoryOutputRequest != null
                        ? (src.InventoryOutputRequest.RequestType == OutputRequestType.Fuel ? "Fuel" : "Supply")
                        : null))
                .ForMember(dest => dest.ReasonsInventoryRemovalDescription, opt => opt.MapFrom(src => src.ReasonsInventoryRemoval.Description))
                .ForMember(dest => dest.WorkAreaName, opt => opt.MapFrom(src => src.WorkArea.WorkAreaName))
                .ForMember(dest => dest.CostCenterName, opt => opt.MapFrom(src => src.CostCenter.CostCenterName))
                .ForMember(dest => dest.RequestDate, opt => opt.MapFrom(src =>
                    src.InventoryOutputRequest != null ? (DateTime?)src.InventoryOutputRequest.CreatedAt : null));

            CreateMap<InventoryOutputs, GetInventoryOutputDetailDto>()
                .ForMember(dest => dest.SupplyRequestDetail, opt => opt.MapFrom(src =>
                    src.InventoryOutputRequest != null && src.InventoryOutputRequest.RequestType == OutputRequestType.Supply
                        ? src.InventoryOutputRequest
                        : null))
                .ForMember(dest => dest.FuelRequestDetail, opt => opt.MapFrom(src =>
                    src.InventoryOutputRequest != null && src.InventoryOutputRequest.RequestType == OutputRequestType.Fuel
                        ? src.InventoryOutputRequest
                        : null))
                .ForMember(dest => dest.InventoryStockInformations, opt => opt.Ignore());
        }
    }

    public static class InventoryOutputMapper
    {
        public static InventoryOutputs ToInventoryOutputEntity(
            this Commands.ApproveSupplyRequestCommand request,
            InventoryOutputRequest outputRequest,
            string code)
        {
            return new InventoryOutputs
            {
                Id = Guid.NewGuid(),
                Code = code,
                Observations = request.Observations,
                Status = InventoryOutputsStatus.OutputPending,
                BranchId = outputRequest.BranchId,
                WorkAreaId = outputRequest.WorkAreaId,
                CostCenterId = outputRequest.CostCenterId,
                InventoryOutputRequestId = outputRequest.Id,
                ReasonsInventoryRemovalId = request.ReasonInventoryRemovalId
            };
        }
    }
}
