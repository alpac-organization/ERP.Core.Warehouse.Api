using ERP.Core.Database.Domain.Enums;

namespace ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Dtos;

public class CustomerDetail
{
    public Guid CustomerId { get; set; }
    public string? CIFCode { get; set; }
    public string LegalName { get; set; } = null!;
    public string? TradeName { get; set; }
    public string? IdentificationNumber { get; set; }
    public CustomerType CustomerType { get; set; }
    public IdentificationType? IdentificationType { get; set; }
    public TaxRegimeType? TaxRegime { get; set; }
    public Guid? AgencyId { get; set; }
    public string? AgencyName { get; set; }
    public int CreditDays { get; set; }
    public int GraceDays { get; set; }
    public string? Address { get; set; }
    public List<CustomerContactDto> Contacts { get; set; } = [];
    public List<CustomerCostCenterDto> CostCenters { get; set; } = [];
    public List<CustomerAttachmentDto> Attachments { get; set; } = [];
}
