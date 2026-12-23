using AutoMapper;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Catalogs;
using ERP.Core.Warehouse.Api.Application.Features.Warehouses.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Dtos.Operational;
using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Dtos.Warehouse;
using ERP.Core.Warehouse.Api.Application.Features.Warehouses.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Commons.Mappings;

public class LotsProfile : Profile
{
    public LotsProfile()
    {
        CreateMap<Lots, LotListItemDto>()
            .ForMember(dest => dest.Width, opt => opt.MapFrom(src => src.LotsCapacity != null ? src.LotsCapacity.Width : 0m))
            .ForMember(dest => dest.Length, opt => opt.MapFrom(src => src.LotsCapacity != null ? src.LotsCapacity.Length : 0m))
            .ForMember(dest => dest.Area, opt => opt.MapFrom(src => src.LotsCapacity != null ? src.LotsCapacity.TotalAreaM2 : 0m))
            .ForMember(dest => dest.PositionX, opt => opt.MapFrom(src => src.LotsCoordinates != null ? (decimal?)src.LotsCoordinates.PositionX : null))
            .ForMember(dest => dest.PositionY, opt => opt.MapFrom(src => src.LotsCoordinates != null ? (decimal?)src.LotsCoordinates.PositionY : null))
            .ForMember(dest => dest.PositionZ, opt => opt.MapFrom(src => src.LotsCoordinates != null ? (decimal?)src.LotsCoordinates.PositionZ : null))
            .ForMember(dest => dest.RotationY, opt => opt.MapFrom(src => src.LotsCoordinates != null ? (decimal?)src.LotsCoordinates.RotationY : null));

        CreateMap<LotsCapacity, LotCapacitiesDto>();

        CreateMap<LotsCoordinates, LotCoordinatesDto>();

        CreateMap<LotsPositions, LotPositionInformation>();

        // Layout de tramos por seccion
        CreateMap<Lots, LotLayoutItemDto>()
            .ForMember(dest => dest.LotId, opt => opt.MapFrom(src => src.Id))
            .ForMember(dest => dest.Code, opt => opt.MapFrom(src => src.Code))
            .ForMember(dest => dest.Width, opt => opt.MapFrom(src => src.LotsCapacity != null ? src.LotsCapacity.Width : 0m))
            .ForMember(dest => dest.Length, opt => opt.MapFrom(src => src.LotsCapacity != null ? src.LotsCapacity.Length : 0m))
            .ForMember(dest => dest.HasCoordinates, opt => opt.MapFrom(src => src.LotsCoordinates != null))
            .ForMember(dest => dest.PositionX, opt => opt.MapFrom(src => src.LotsCoordinates != null ? src.LotsCoordinates.PositionX : 0m))
            .ForMember(dest => dest.PositionY, opt => opt.MapFrom(src => src.LotsCoordinates != null ? src.LotsCoordinates.PositionY : 0m))
            .ForMember(dest => dest.PositionZ, opt => opt.MapFrom(src => src.LotsCoordinates != null ? src.LotsCoordinates.PositionZ : 0m))
            .ForMember(dest => dest.RotationY, opt => opt.MapFrom(src => src.LotsCoordinates != null ? src.LotsCoordinates.RotationY : 0m));

        CreateMap<Sections, LotLayoutDto>()
            .ForMember(dest => dest.SectionId, opt => opt.MapFrom(src => src.Id))
            .ForMember(dest => dest.SectionCode, opt => opt.MapFrom(src => src.Code))
            .ForMember(dest => dest.SectionIsActive, opt => opt.MapFrom(src => src.IsActive))
            .ForMember(dest => dest.SectionWidth, opt => opt.MapFrom(src => src.SectionCapacity != null ? src.SectionCapacity.Width : 0m))
            .ForMember(dest => dest.SectionLength, opt => opt.MapFrom(src => src.SectionCapacity != null ? src.SectionCapacity.Length : 0m))
            .ForMember(dest => dest.SectionPositionX, opt => opt.MapFrom(src => src.SectionCoordinates != null ? src.SectionCoordinates.PositionX : 0m))
            .ForMember(dest => dest.SectionPositionY, opt => opt.MapFrom(src => src.SectionCoordinates != null ? src.SectionCoordinates.PositionY : 0m))
            .ForMember(dest => dest.Lots, opt => opt.Ignore());

        // Actualizacion desde Lots (Patch)
        CreateMap<LotsCapacity, LotsCapacity>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.DeletedAt, opt => opt.Ignore())
            .ForMember(dest => dest.LotsId, opt => opt.Ignore())
            .ForMember(dest => dest.Lot, opt => opt.Ignore());
    }
}

public static class LotMapper
{
    public static Lots ToLotsEntity(this RegisterLotItem item, Guid sectionId, string code)
    {
        return new Lots
        {
            Id = Guid.NewGuid(),
            Code = code,
            SectionId = sectionId,
            NominalRows = item.NominalRows,
            NominalColumns = item.NominalColumns,
            Status = RackStatus.Available
        };
    }

    public static LotsPositions ToLotsPositionEntity(Guid lotId, string positionCode, int row, int column, decimal width, decimal length)
    {
        return new LotsPositions
        {
            LotId = lotId,
            PositionCode = positionCode,
            Row = row,
            Column = column,
            Level = 1,
            Status = RackStatus.Available,
            AllowsStocking = true,
            Width = width,
            Length = length,
            AreaM2 = width * length
        };
    }

    public static LotsCoordinates ToLotCoordinatesEntity(this CreateLotCoordinatesCommand request, Guid lotId)
    {
        return new LotsCoordinates
        {
            Id = Guid.NewGuid(),
            LotId = lotId,
            PositionX = request.PositionX,
            PositionY = request.PositionY,
            PositionZ = request.PositionZ,
            RotationY = request.RotationY
        };
    }

    public static LotsCoordinates ToLotCoordinateEntity(this RegisterLotItem item, Guid lotId)
    {
        return new LotsCoordinates
        {
            Id = Guid.NewGuid(),
            LotId = lotId,
            PositionX = item.PositionX,
            PositionY = item.PositionY,
            PositionZ = item.PositionZ,
            RotationY = item.RotationY
        };
    }
}