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
    public string? TradeName { get; set; }
    public string? IdentificationNumber { get; set; }
    public CustomerType? CustomerType { get; set; }
    public IdentificationType? IdentificationType { get; set; }
    public TaxRegimeType? TaxRegime { get; set; }
    public bool ClearTaxRegime { get; set; }
    public Guid? AgencyId { get; set; }
    public bool ClearAgency { get; set; }
    public int? CreditDays { get; set; }
    public int? GraceDays { get; set; }
    public string? Address { get; set; }

    /// <summary>
    ///     Contactos a reemplazar. null = no tocar.
    /// </summary>
    public List<CustomerContactInput>? Contacts { get; set; }

    /// <summary>
    ///     Centros de costo donde se atiende al cliente. null = no tocar.
    /// </summary>
    public List<Guid>? CostCenterIds { get; set; }

    /// <summary>
    ///     Nuevos adjuntos a agregar. null = no agregar.
    /// </summary>
    public List<CustomerAttachmentInput>? NewAttachments { get; set; }

    /// <summary>
    ///     Ids de adjuntos existentes a eliminar. [] = no eliminar.
    /// </summary>
    public List<Guid> AttachmentIdsToDelete { get; set; } = [];
}
