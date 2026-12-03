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
    public Guid? AgencyId { get; set; }
    public bool ClearAgency { get; set; }
    public int? CreditDays { get; set; }
    public int? GraceDays { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? ContactName { get; set; }
    public string? ContactEmail { get; set; }

    /// <summary>
    ///     Nuevos adjuntos a agregar. null = no agregar.
    /// </summary>
    public List<CustomerAttachmentInput>? NewAttachments { get; set; }

    /// <summary>
    ///     Ids de adjuntos existentes a eliminar. [] = no eliminar.
    /// </summary>
    public List<Guid> AttachmentIdsToDelete { get; set; } = [];
}
