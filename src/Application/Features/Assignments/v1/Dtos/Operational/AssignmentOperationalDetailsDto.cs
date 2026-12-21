using ERP.Core.Database.Domain.Enums;

namespace ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Dtos.Operational
{
    public class AssignmentOperationalDetailsDto : AssignmentOperationalDto
    {
        public string? Observations { get; set; }
        public string? AdditionalData { get; set; }
        public int? OutsourcedCrewCount { get; set; }
        public string? OutsourcedMachinerySupplier { get; set; }

        public WarehouseInformation? WarehouseInformation { get; set; }

        /// <summary>
        /// Cliente consignatario de la mercancía dentro de la DUCA.
        /// </summary>
        public Guid? ConsigneeCustomerId { get; set; }
        public string? ConsigneeCustomerName { get; set; }
    }


    public class WarehouseInformation
    {
        public Guid WarehouseId { get; set; }
        public string Code { get; set; } = string.Empty;
        public WarehouseType WarehouseType { get; set; }
    }
}