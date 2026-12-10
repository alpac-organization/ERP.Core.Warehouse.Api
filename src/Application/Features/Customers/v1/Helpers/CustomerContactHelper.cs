using System.Text.Json;
using ERP.Core.Database.Domain.Entities.Catalogs;
using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Helpers;

public static class CustomerContactHelper
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static List<CustomerContactDto> Deserialize(string? contactsJson)
    {
        if (string.IsNullOrWhiteSpace(contactsJson))
            return [];

        var contacts = JsonSerializer.Deserialize<List<CustomerContact>>(contactsJson, JsonOptions) ?? [];

        return contacts.Select(c => new CustomerContactDto
        {
            ContactId = c.ContactId,
            Name = c.Name,
            Position = c.Position,
            IsPrimary = c.IsPrimary,
            Phones = c.Phones.Select(p => new CustomerContactPhoneDto { Number = p.Number, Label = p.Label }).ToList(),
            Emails = c.Emails.Select(e => new CustomerContactEmailDto { Email = e.Email, Label = e.Label }).ToList()
        }).ToList();
    }

    public static string? Serialize(IEnumerable<CustomerContactInput>? contacts)
    {
        if (contacts is null)
            return null;

        var list = contacts.Select(c => new CustomerContact
        {
            ContactId = c.ContactId.HasValue && c.ContactId.Value != Guid.Empty ? c.ContactId.Value : Guid.NewGuid(),
            Name = c.Name.Trim(),
            Position = string.IsNullOrWhiteSpace(c.Position) ? null : c.Position.Trim(),
            IsPrimary = c.IsPrimary,
            Phones = c.Phones.Select(p => new CustomerContactPhone
            {
                Number = p.Number.Trim(),
                Label = string.IsNullOrWhiteSpace(p.Label) ? null : p.Label.Trim()
            }).ToList(),
            Emails = c.Emails.Select(e => new CustomerContactEmail
            {
                Email = e.Email.Trim(),
                Label = string.IsNullOrWhiteSpace(e.Label) ? null : e.Label.Trim()
            }).ToList()
        }).ToList();

        return list.Count == 0 ? null : JsonSerializer.Serialize(list, JsonOptions);
    }
}
