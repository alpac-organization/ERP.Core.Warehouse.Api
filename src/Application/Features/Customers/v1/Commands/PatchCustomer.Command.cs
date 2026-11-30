using MediatR;
using System.Text.Json.Serialization;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Domain.Entities.Bases;

using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Commands;

public class PatchCustomerCommand : BaseRequest, IRequest<CustomerIdResult>
{
    [JsonIgnore]
    public Guid CustomerId { get; set; }

    public string? LegalName { get; set; }
    public string? IdentificationNumber { get; set; }
    public CustomerType? CustomerType { get; set; }
    public IdentificationType? IdentificationType { get; set; }
    public Guid? ConsigneeId { get; set; }
    public bool ClearConsignee { get; set; }
    public int? CreditDays { get; set; }
    public int? GraceDays { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
}
