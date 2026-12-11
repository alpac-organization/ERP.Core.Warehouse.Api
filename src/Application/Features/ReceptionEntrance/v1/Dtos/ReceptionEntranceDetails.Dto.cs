using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Domain.Entities.Bases;

namespace ERP.Core.Warehouse.Api.Application.Features.ReceptionEntrance.v1.Dtos
{
    public class ReceptionEntranceDetailsDto : ReceptionEntranceDto
    {
        public ReceptionTransportEntranceDto ReceptionTransportEntranceInformation { get; set; } = new();
        public string? AdditionalData { get; set; }

        public CustomBranchesInformation CustomBranchesInformation { get; set; } = new();
        public DateTime CreatedAt { get; set; }
    }

    public class ReceptionTransportEntranceDto
    {
        public string DriverName { get; set; } = null!;
        public string DriverLicense { get; set; } = null!;
        public string? TransportCompany { get; set; }
        public string VehiclePlateNumber { get; set; } = null!;
        public string? VehicleChassisNumber { get; set; }
        public string? ContainerPlateNumber { get; set; }
        public string? ContainerChassisNumber { get; set; }
        public TransportUnit TransportUnit { get; set; }
        public DateTime? VehicleExit { get; set; }
        public DateTime? ContainerExit { get; set; }
    }
}