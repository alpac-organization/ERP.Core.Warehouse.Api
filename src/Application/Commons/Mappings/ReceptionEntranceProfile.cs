using AutoMapper;
using ERP.Core.Database.Domain.Entities.Operations;
using ERP.Core.Database.Domain.Entities.Warehouse;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Warehouse.Api.Application.Features.ReceptionEntrance.v1.Dtos;
using Commands = ERP.Core.Warehouse.Api.Application.Features.ReceptionEntrance.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Commons.Mappings
{
    public class ReceptionEntranceProfile : Profile
    {
        public ReceptionEntranceProfile()
        {
            //Mapper Get entrance.
            CreateMap<ReceptionEntrance, ReceptionEntranceDto>()
                .ForMember(dest => dest.ReceptionEntranceId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.VehiclePlateNumber, opt => opt.MapFrom(src => src.ReceptionTransport.VehiclePlateNumber))
                .ForMember(dest => dest.VehicleExit, opt => opt.MapFrom(src => src.ReceptionTransport.VehicleExit))
                .ForMember(dest => dest.ContainerExit, opt => opt.MapFrom(src => src.ReceptionTransport.ContainerExit))
                .ForMember(dest => dest.DocumentType, opt => opt.MapFrom(src => src.OperationalOrders.FirstOrDefault() != null ? src.OperationalOrders.FirstOrDefault()!.DocumentType : default));

            CreateMap<ReceptionEntrance, ReceptionEntranceDetailsDto>()
                .ForPath(dest => dest.CustomBranchesInformation, opt => opt.MapFrom(src => src.CustomsBranches))
                .ForPath(dest => dest.ReceptionTransportEntranceInformation, opt => opt.MapFrom(src => src.ReceptionTransport))
                .IncludeBase<ReceptionEntrance, ReceptionEntranceDto>();

            CreateMap<ReceptionTransportEntrance, ReceptionTransportEntranceDto>();

        }
    }

    public static class ReceptionEntranceMapper
    {

        #region Información recepción
        
        public static ReceptionEntrance ToReceptionEntranceEntity(this Commands.CreateReceptionEntranceCommand command)
        {
            return new()
            {
                IsActive = true,
                Id = Guid.NewGuid(),                
                SealNumber = command.GeneralInformation.SealNumber,
                CountryOfOrigin = command.GeneralInformation.CountryOrigin,
                CustomBranchId = command.GeneralInformation.CustomBranchId,
                ContainerNumber = command.GeneralInformation.ContainerNumber,
            };
        }

        #endregion

        #region Información de transporte

        public static ReceptionTransportEntrance ToTransportEntranceEntity(this Commands.CreateReceptionEntranceCommand command, Guid receptionEntranceId)
        {
            return new()
            {
                Id = Guid.NewGuid(),
                ReceptionEntranceId = receptionEntranceId,
                DriverName = command.TransportInformation.DriverName,
                DriverLicense = command.TransportInformation.DriverLicense,
                TransportCompany = command.TransportInformation.TransportCompany,
                TransportUnit = command.TransportInformation.TransportUnit,
                VehiclePlateNumber = command.TransportInformation.VehiclePlateNumber,
                VehicleChassisNumber = command.TransportInformation.VehicleChassisNumber,
                ContainerPlateNumber = command.TransportInformation.ContainerPlateNumber,
                ContainerChassisNumber = command.TransportInformation.ContainerChassisNumber,
            };
        }
        
        #endregion

        #region Mapear imagenes

        public static ImagesInformation ToImagesInformation(string imageUrl)
        {
            return new()
            {
                ImageId = Guid.NewGuid(),
                ImageUrl = imageUrl
            };
        }
        
        #endregion

        public static AssignmentOperational FromReceptionToAssignmentOperationalEntity(this Commands.CustomsDeclarationInformation command)
        {
            var assignment = new AssignmentOperational
            {
                Id = Guid.NewGuid(),
                IsActive = true,
                Status = AssignmentOperationalStatus.Pending,
                Observations = command.Observations,
                AdditionalData = "{}"
            };

            assignment.AssignmentMerchandises.Add(new AssignmentMerchandise
            {
                Id = Guid.NewGuid(),
                IsActive = true,
                AssignmentOperationalId = assignment.Id,
                MerchandiseDescription = command.ProductDescription,
                Status = AssignmentOperationalStatus.Pending,
                WarehouseId = null,
                AdditionalData = "{}"
            });

            return assignment;
        }
    }
}

