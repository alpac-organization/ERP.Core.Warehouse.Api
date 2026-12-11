using ERP.Core.Database.Domain.Entities.Bases;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.ReceptionEntrance.v1.Dtos;
using ERP.Core.Warehouse.Api.Application.Features.SupplyRequests.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.OperationalOrders.v1.Dtos
{
    public class OperationalOrderDetailsDto : OperationalOrderDto
    {
        public string? ShippingCompany { get; set; }
        public string? Sender { get; set; }
        public decimal? TotalWeight { get; set; }
        public decimal? TotalPackagesCount { get; set; }
        public string? Description { get; set; }
        public string? PolicyNumber { get; set; }
        public bool? HasConsignees { get; set; }
        public bool? IsInTransit { get; set; }

        /// <summary>
        /// Agencia que trajo la carga (operativo).
        /// </summary>
        public Guid? AgencyId { get; set; }

        /// <summary>
        /// Consignatarios/clientes de la DUCA. La DUCA no se duplica; los clientes se asocian aquí.
        /// </summary>
        public List<OperationalOrderConsigneeDto> Consignees { get; set; } = [];


        //Información de recepción de alpac.
        public CustomerDto? CustomerInformation { get; set; }
        public Database.Domain.Entities.Bases.CostCenterInformation? CostCenterInformation { get; set; }
        public ReceptionEntranceDetailsDto? ReceptionEntranceInformation { get; set; }
    }

    public class OperationalOrderConsigneeDto
    {
        public Guid OperationalOrderConsigneeId { get; set; }
        public Guid CustomerId { get; set; }
        public string? CustomerName { get; set; }
        public string? CustomerCif { get; set; }
    }

}