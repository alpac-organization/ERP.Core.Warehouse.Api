using System.Text.Json;
using ERP.Core.Database.Domain.Entities.Catalogs;
using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Helpers.Customers;

public static class CustomerContactHelper
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static List<CustomerContact> Deserialize(string? contactsJson)
    {
        if (string.IsNullOrWhiteSpace(contactsJson))
            return [];

        return JsonSerializer.Deserialize<List<CustomerContact>>(contactsJson, JsonOptions) ?? [];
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
            Phones = [.. c.Phones.Select(p => new CustomerContactPhone
            {
                Number = p.Number.Trim(),
                Label = string.IsNullOrWhiteSpace(p.Label) ? null : p.Label.Trim()
            })],
            Emails = [.. c.Emails.Select(e => new CustomerContactEmail
            {
                Email = e.Email.Trim(),
                Label = string.IsNullOrWhiteSpace(e.Label) ? null : e.Label.Trim()
            })]
        }).ToList();

        return list.Count == 0 ? null : JsonSerializer.Serialize(list, JsonOptions);
    }
}
