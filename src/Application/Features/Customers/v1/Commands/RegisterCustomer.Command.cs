using MediatR;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Domain.Entities.Bases;
using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Commands;

public class RegisterCustomerCommand : BaseRequest, IRequest<CustomerIdResult>
{
    public string LegalName { get; set; } = null!;
    public string? IdentificationNumber { get; set; } = null!;
    public string? Phone { get; set; }
    public string? Address { get; set; }

    public CustomerType CustomerType { get; set; }
    public IdentificationType? IdentificationType { get; set; }

    public Guid? ConsigneeId { get; set; }
    public int CreditDays { get; set; }
    public int GraceDays { get; set; }
}