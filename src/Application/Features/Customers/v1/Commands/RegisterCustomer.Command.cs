using MediatR;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Commands;

public class RegisterCustomerCommand : BaseRequest, IRequest<CustomerIdResult>
{
    public string LegalName { get; set; } = null!;
    public string? TradeName { get; set; }
    public string? IdentificationNumber { get; set; } = null!;
    public string? Address { get; set; }

    public CustomerType CustomerType { get; set; }
    public IdentificationType? IdentificationType { get; set; }
    public TaxRegimeType? TaxRegime { get; set; }

    public Guid? AgencyId { get; set; }
    public int CreditDays { get; set; }
    public int GraceDays { get; set; }

    public List<CustomerContactInput>? Contacts { get; set; } = [];
    public List<Guid>? CostCenterIds { get; set; } = [];
    public List<CustomerAttachmentInput>? Attachments { get; set; } = [];
}
