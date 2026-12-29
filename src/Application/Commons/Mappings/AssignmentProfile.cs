using AutoMapper;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Catalogs;
using ERP.Core.Database.Domain.Entities.Operations;

using ERP.Core.Warehouse.Api.Application.Helpers.Assignments;
using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Dtos.Warehouse;
using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Dtos.Operational;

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
                .ForMember(dest => dest.ReceptionCode, opt => opt.MapFrom(src => src.OperationalOrder.Reception.ReceptionCode))
                .ForMember(dest => dest.PoCode, opt => opt.MapFrom(src => src.OperationalOrder.PoCode))
                .ForMember(dest => dest.DocumentNumber, opt => opt.MapFrom(src => src.OperationalOrder.DocumentNumber))
                .ForMember(dest => dest.DocumentType, opt => opt.MapFrom(src => src.OperationalOrder.DocumentType))
                .ForMember(dest => dest.IsAlerted, opt => opt.MapFrom(src => src.OperationalOrder.IsAlerted))
                .ForMember(dest => dest.CustomerId, opt => opt.MapFrom(src => src.OperationalOrderConsignee != null ? (Guid?)src.OperationalOrderConsignee.CustomerId : null))
                .ForMember(dest => dest.CustomerName, opt => opt.MapFrom(src =>
                    src.OperationalOrderConsignee != null && src.OperationalOrderConsignee.Customer != null
                        ? (src.OperationalOrderConsignee.Customer.TradeName ?? src.OperationalOrderConsignee.Customer.LegalName)
                        : null))
                .ForMember(dest => dest.TotalMerchandiseCount, opt => opt.MapFrom(src =>
                    src.AssignmentMerchandises.Count(m => m.IsActive && m.DeletedAt == null)))
                .ForMember(dest => dest.MerchandiseWithWarehouseCount, opt => opt.MapFrom(src =>
                    src.AssignmentMerchandises.Count(m => m.IsActive && m.DeletedAt == null && m.WarehouseId.HasValue)))
                .ForMember(dest => dest.MerchandiseWithCollaboratorsCount, opt => opt.MapFrom(src =>
                    src.AssignmentMerchandises.Count(m => m.IsActive && m.DeletedAt == null && (m.HasOutsourcedCrew || m.Collaborators.Any(c => c.IsActive && c.DeletedAt == null)))))
                .ForMember(dest => dest.MerchandiseWithEquipmentCount, opt => opt.MapFrom(src =>
                    src.AssignmentMerchandises.Count(m => m.IsActive && m.DeletedAt == null && (m.EquipmentId.HasValue || m.HasOutsourcedMachinery))));

            CreateMap<AssignmentOperational, AssignmentOperationalDetailsDto>()
                .ForMember(dest => dest.IsAlerted, opt => opt.MapFrom(src => src.OperationalOrder.IsAlerted))
                .ForMember(dest => dest.Observations, opt => opt.MapFrom(src => src.Observations))
                .ForMember(dest => dest.AdditionalDataAssignmentOperational, opt => opt.MapFrom(src => src.AdditionalData))
                .ForMember(dest => dest.Consignee, opt => opt.MapFrom(src =>
                    src.OperationalOrderConsignee == null
                        ? null
                        : new AssignmentConsigneeDto
                        {
                            OperationalOrderConsigneeId = src.OperationalOrderConsignee.Id,
                            CustomerId = src.OperationalOrderConsignee.CustomerId,
                            CustomerLegalName = src.OperationalOrderConsignee.Customer != null ? src.OperationalOrderConsignee.Customer.LegalName : null,
                            CustomerTradeName = src.OperationalOrderConsignee.Customer != null ? src.OperationalOrderConsignee.Customer.TradeName : null,
                            CustomerCode = src.OperationalOrderConsignee.Customer != null ? src.OperationalOrderConsignee.Customer.CIFCode : null,
                            CustomerType = src.OperationalOrderConsignee.Customer != null ? src.OperationalOrderConsignee.Customer.CustomerType : null
                        }))
                .ForMember(dest => dest.Merchandises, opt => opt.MapFrom(src => src.AssignmentMerchandises.Where(m => m.IsActive && m.DeletedAt == null)))
                .ForMember(dest => dest.OtherReceptionAssignments, opt => opt.Ignore())
                .IncludeBase<AssignmentOperational, AssignmentOperationalDto>();

            CreateMap<AssignmentOperational, ReceptionAssignmentShortcutDto>()
                .ForMember(dest => dest.AssignmentId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.OperationalOrderId, opt => opt.MapFrom(src => src.OperationalOrderId))
                .ForMember(dest => dest.ReceptionCode, opt => opt.MapFrom(src =>
                    src.OperationalOrder.Reception != null ? src.OperationalOrder.Reception.ReceptionCode : null))
                .ForMember(dest => dest.PoCode, opt => opt.MapFrom(src => src.OperationalOrder.PoCode))
                .ForMember(dest => dest.CustomerName, opt => opt.MapFrom(src =>
                    src.OperationalOrderConsignee != null && src.OperationalOrderConsignee.Customer != null
                        ? (src.OperationalOrderConsignee.Customer.TradeName ?? src.OperationalOrderConsignee.Customer.LegalName)
                        : null))
                .ForMember(dest => dest.Status, opt => opt.MapFrom(src => src.Status));

            CreateMap<AssignmentMerchandise, AssignmentMerchandiseDetailsDto>()
                .ForMember(dest => dest.AssignmentMerchandiseId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.Status, opt => opt.MapFrom(src => src.Status))
                .ForMember(dest => dest.MerchandiseName, opt => opt.MapFrom(src => src.Merchandise != null ? src.Merchandise.Name : null))
                .ForMember(dest => dest.Category, opt => opt.MapFrom(src => src.Merchandise != null ? src.Merchandise.Category : null))
                .ForMember(dest => dest.MerchandisePresentationName, opt => opt.MapFrom(src => src.MerchandisePresentation != null ? src.MerchandisePresentation.Name : null))
                .ForMember(dest => dest.AdditionalDataAssignmentMerchandise, opt => opt.MapFrom(src => src.AdditionalData))
                .ForMember(dest => dest.Warehouse, opt => opt.MapFrom(src => src.Warehouse == null ? null : new WarehouseInformation
                {
                    WarehouseId = src.Warehouse.Id,
                    Code = src.Warehouse.Code ?? string.Empty,
                    WarehouseType = src.Warehouse.WarehouseType
                }))
                .ForMember(dest => dest.Equipment, opt => opt.MapFrom(src => src.Equipment == null ? null : new AssignmentEquipmentDto
                {
                    EquipmentId = src.Equipment.Id,
                    Code = src.Equipment.Code,
                    Brand = src.Equipment.Brand,
                    Model = src.Equipment.Model,
                    SerialNumber = src.Equipment.SerialNumber,
                    LicensePlate = src.Equipment.LicensePlate,
                    Year = src.Equipment.Year,
                    TankCapacityLiters = src.Equipment.TankCapacityLiters,
                    Status = src.Equipment.Status,
                    EquipmentTypeId = src.Equipment.EquipmentTypeId,
                    EquipmentTypeCode = src.Equipment.EquipmentType != null ? src.Equipment.EquipmentType.Code : null,
                    EquipmentTypeName = src.Equipment.EquipmentType != null ? src.Equipment.EquipmentType.Name : null,
                    FuelTypes = src.Equipment.FuelTypes != null ? src.Equipment.FuelTypes.Select(f => f.FuelType).ToList() : new List<FuelType>()
                }))
                .ForMember(dest => dest.Collaborators, opt => opt.MapFrom(src => src.Collaborators.Where(c => c.IsActive && c.DeletedAt == null)))
                .ForMember(dest => dest.StockPlacements, opt => opt.MapFrom(src => src.StockPlacements))
                .ForMember(dest => dest.Codes, opt => opt.MapFrom(src => src.Codes));

            CreateMap<AssignmentCollaborators, AssignmentCollaboratorDto>()
                .ForMember(dest => dest.AssignmentCollaboratorId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.CollaboratorCode, opt => opt.MapFrom(src => src.Collaborator.CollaboratorCode))
                .ForMember(dest => dest.FullName, opt => opt.MapFrom(src => src.Collaborator.FullName))
                .ForMember(dest => dest.IdentificationNumber, opt => opt.MapFrom(src => src.Collaborator.IdentificationNumber));

            CreateMap<Codes, AssignmentCodeDto>()
                .ForMember(dest => dest.CodeId, opt => opt.MapFrom(src => src.Id));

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

        public static AssignmentOperational ToAssignmentOperationalEntity(
            this Commands.CreateAssignmentCommand command, Guid? consigneeId, bool isOperationalOrderInfoComplete)
        {
            var merchandises = command.Merchandises ?? [];

            return new()
            {
                Id = Guid.NewGuid(),
                IsActive = true,
                Status = AssignmentCompletenessHelper.ResolveAssignmentStatus(command, isOperationalOrderInfoComplete),
                Observations = command.Observations,
                OperationalOrderId = command.OperationalOrderId,
                OperationalOrderConsigneeId = consigneeId,
                HasCollaboratorsAssigned = merchandises.Any(AssignmentCompletenessHelper.HasCollaborators),
                HasEquipmentAssigned = merchandises.Any(AssignmentCompletenessHelper.HasEquipment),
                AdditionalData = "{}"
            };
        }

        public static AssignmentMerchandise ToAssignmentMerchandiseEntity(
            this Commands.CreateAssignmentMerchandiseCommand command, Guid assignmentOperationalId, bool isOperationalOrderInfoComplete)
        {
            var hasOutsourcedCrew = command.OutsourcedCrews is { Count: > 0 };
            var hasOutsourcedMachinery = command.OutsourcedMachineries is { Count: > 0 };

            var outsourcedResources = hasOutsourcedCrew || hasOutsourcedMachinery
                ? new List<OutsourcedResource>
                {
                    new OutsourcedResource
                    {
                        OutsourcedCrews = command.OutsourcedCrews is { Count: > 0 } crews
                            ? crews
                                .Select(c => new OutsourcedCrew
                                {
                                    Name = c.Name,
                                    IdentificationNumber = c.IdentificationNumber
                                })
                                .ToList()
                            : [],
                        OutsourcedMachineries = command.OutsourcedMachineries is { Count: > 0 } machineries
                            ? machineries
                                .Select(m => new OutsourcedMachinery
                                {
                                    Type = m.Type,
                                    Supplier = m.Supplier,
                                    Chasis = m.Chasis
                                })
                                .ToList()
                            : null
                    }
                }
                : new List<OutsourcedResource>();

            var additionalData = new AdditionalDataAssingmentMerchandise
            {
                OutsourcedResource = outsourcedResources,
                PositionatingInformation = []
            };

            return new()
            {
                Id = Guid.NewGuid(),
                IsActive = true,
                AssignmentOperationalId = assignmentOperationalId,
                MerchandiseId = command.MerchandiseId,
                MerchandisePresentationId = command.MerchandisePresentationId,
                WarehouseId = command.WarehouseId,
                MerchandiseDescription = command.MerchandiseDescription,
                Quantity = command.Quantity,
                Weight = command.Weight,
                PackageCount = command.PackageCount,
                Status = AssignmentCompletenessHelper.ResolveMerchandiseStatus(command, isOperationalOrderInfoComplete),
                AdditionalData = System.Text.Json.JsonSerializer.Serialize(additionalData, new System.Text.Json.JsonSerializerOptions { PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.SnakeCaseLower }),
                EquipmentId = command.EquipmentId,
                HasOutsourcedCrew = hasOutsourcedCrew,
                HasOutsourcedMachinery = hasOutsourcedMachinery,
                MerchandiseType = command.MerchandiseType,
                Observations = command.Observations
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
