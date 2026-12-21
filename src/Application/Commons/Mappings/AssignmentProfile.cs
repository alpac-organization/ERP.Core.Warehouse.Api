using AutoMapper;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Catalogs;
using ERP.Core.Database.Domain.Entities.Operations;

using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Dtos.Operational;
using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Dtos.Warehouse;

using Commands = ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Commands.Operational;
using WarehouseCommands = ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Commands.Warehouse;
using OperationalCommands = ERP.Core.Warehouse.Api.Application.Features.OperationalOrders.v1.Commands;

namespace ERP.Core.Warehouse.Api.Application.Commons.Mappings
{
    public class AssignmentProfile : Profile
    {
        private static string? GetFirstMerchandiseName(AssignmentOperational src)
        {
            var m = src.AssignmentMerchandises.FirstOrDefault()?.Merchandise;
            return m?.Name;
        }

        public AssignmentProfile()
        {
            _ = CreateMap<AssignmentOperational, AssignmentOperationalDto>()
                .ForMember(dest => dest.AssignmentId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.IsAlerted, opt => opt.MapFrom(src => src.OperationalOrder.IsAlerted))
                .ForMember(dest => dest.PoCode, opt => opt.MapFrom(src => src.OperationalOrder.PoCode))
                .ForMember(dest => dest.ReceptionCode, opt => opt.MapFrom(src => src.OperationalOrder.Reception.ReceptionCode))
                .ForMember(dest => dest.OperationalOrderConsigneeId, opt => opt.MapFrom(src => src.OperationalOrderConsigneeId))
                .ForMember(dest => dest.MerchandiseName, opt => opt.MapFrom(src => GetFirstMerchandiseName(src)));

            CreateMap<AssignmentOperational, AssignmentOperationalDetailsDto>()
                .ForPath(dest => dest.WarehouseInformation, opt => opt.MapFrom(src => src.AssignmentMerchandises.FirstOrDefault() != null ? src.AssignmentMerchandises.First().Warehouse : null))
                .ForMember(dest => dest.ConsigneeCustomerId, opt => opt.MapFrom(src =>
                    src.OperationalOrderConsignee == null ? (Guid?)null : src.OperationalOrderConsignee.CustomerId))
                .ForMember(dest => dest.ConsigneeCustomerName, opt => opt.MapFrom(src =>
                    src.OperationalOrderConsignee != null && src.OperationalOrderConsignee.Customer != null
                        ? src.OperationalOrderConsignee.Customer.LegalName
                        : null))
                .IncludeBase<AssignmentOperational, AssignmentOperationalDto>();

            CreateMap<AssignmentStockPlacements, AssignmentStockPlacementsInformation>()
                .ForPath(dest => dest.SectionInformation, opt => opt.MapFrom(src => src.Section))
                .ForPath(dest => dest.LotPositionInformation, opt => opt.MapFrom(src => src.LotPosition))
                .ForPath(dest => dest.RackPositionInformation, opt => opt.MapFrom(src => src.RackPosition));

            CreateMap<AssignmentOperational, MerchandiseLocationDetailsDto>()
                .ForMember(dest => dest.WarehouseInformation, opt => opt.MapFrom(src => src.AssignmentMerchandises.FirstOrDefault() != null ? src.AssignmentMerchandises.First().Warehouse : null))
                .ForMember(dest => dest.OperationalOrderInformation, opt => opt.MapFrom(src => src.OperationalOrder))
                .ForPath(dest => dest.AssignmentStockPlacementsInformation, opt => opt.MapFrom(src => src.AssignmentMerchandises.FirstOrDefault() != null ? src.AssignmentMerchandises.First().StockPlacements : new List<AssignmentStockPlacements>()))
                ;



            // get de asignamiento de colaboradores (DTO eliminado)
        }
    }

    public static class AssignmentMapper
    {
        #region POST Asignación operativa (cliente + mercadería)

        public static AssignmentOperational ToAssignmentOperationalEntity(this Commands.CreateAssignmentCommand command, Guid? consigneeId)
        {
            return new()
            {
                Id = Guid.NewGuid(),
                IsActive = true,
                Status = AssignmentOperationalStatus.None,
                Observations = command.Observations,
                OperationalOrderId = command.OperationalOrderId,
                OperationalOrderConsigneeId = consigneeId,
                HasCollaboratorsAssigned = command.HasAssignedCollaborators,
                HasEquipmentAssigned = command.Merchandises.Any(m => m.EquipmentId.HasValue),
                AdditionalData = "{}"
            };
        }

        public static AssignmentMerchandise ToAssignmentMerchandiseEntity(this Commands.AssignedMerchandise command, Guid assignmentOperationalId)
        {
            return new()
            {
                Id = Guid.NewGuid(),
                IsActive = true,
                AssignmentOperationalId = assignmentOperationalId,
                MerchandiseId = command.MerchandiseId,
                MerchandisePresentationId = command.MerchandisePresentationId,
                WarehouseId = command.WarehouseId,
                MerchandiseDescription = command.MerchandiseDescription,
                Quantity = command.MerchandiseQuantity,
                Weight = command.MerchandiseWeight,
                PackageCount = command.MerchandisePackageCount,
                Status = AssignmentOperationalStatus.None,
                AdditionalData = "{}",
                EquipmentId = command.EquipmentId,
                HasOutsourcedCrew = command.HasOutsourcedCrew,
                HasOutsourcedMachinery = command.HasOutsourcedMachinery
            };
        }

        #endregion

        #region OP → Asignación (cliente + mercadería)

        public static AssignmentOperational ToAssignmentOperationalEntity(OperationalOrder operationalOrder, OperationalOrderConsignee? consignee)
        {
            return new()
            {
                Id = Guid.NewGuid(),
                IsActive = true,
                Status = AssignmentOperationalStatus.Pending,
                Observations = operationalOrder.Description,
                OperationalOrderId = operationalOrder.Id,
                OperationalOrderConsigneeId = consignee?.Id,
                AdditionalData = "{}"
            };
        }

        public static AssignmentMerchandise ToAssignmentMerchandiseEntity(this OperationalCommands.MerchandiseCreate item, Guid assignmentOperationalId)
        {
            return new()
            {
                Id = Guid.NewGuid(),
                IsActive = true,
                AssignmentOperationalId = assignmentOperationalId,
                MerchandiseId = item.MerchandiseId,
                MerchandisePresentationId = item.MerchandisePresentationId,
                MerchandiseDescription = item.MerchandiseDescription?.Trim(),
                Quantity = item.Quantity,
                Weight = item.Weight,
                PackageCount = item.PackageCount,
                Status = AssignmentOperationalStatus.Pending,
                WarehouseId = null,
                AdditionalData = "{}"
            };
        }

        #endregion

        #region POST Asignar posiciones
        public static List<Guid> GetAllPositionIds(this WarehouseCommands.AssignMerchandiseDesignatedLocationCommand command)
        {
            return [.. command.Sections
                .SelectMany(s => s.Tramos.Concat(s.Racks))
                .SelectMany(b => b.PositionIds)];
        }

        public static Codes ToCodesEntity(this (Guid AssignmentId, CodesType CodeType, (string ImageUrl, string Code) Generated) source)
        {
            return new()
            {
                AssignmentMerchandiseId = source.AssignmentId,
                CodeType = source.CodeType,
                ImageUrl = source.Generated.ImageUrl,
                CodeGenerated = source.Generated.Code
            };
        }

        public static AssignMerchandiseDesignatedLocationDto ToAssignMerchandiseDesignatedLocationDto(this (string CodeQr, string CodeBar) codes)
        {
            return new()
            {
                CodeQr = codes.CodeQr,
                CodeBar = codes.CodeBar
            };
        }

        public static AssignmentStockPlacements ToPlacedStockPlacement(this LotsPositions position, Guid assignmentId, Guid placedByUserId, Guid sectionId)
        {
            return new()
            {
                AssignmentMerchandiseId = assignmentId,
                LotPositionId = position.Id,
                SectionId = sectionId,
                PlacedAt = DateTime.UtcNow,
                PlacedByUserId = placedByUserId
            };
        }

        public static AssignmentStockPlacements ToPlacedStockPlacement(this RackPositions position, Guid assignmentId, Guid placedByUserId, Guid sectionId)
        {
            return new()
            {
                AssignmentMerchandiseId = assignmentId,
                RackPositionId = position.Id,
                SectionId = sectionId,
                PlacedAt = DateTime.UtcNow,
                PlacedByUserId = placedByUserId
            };
        }
        #endregion
    }
}
