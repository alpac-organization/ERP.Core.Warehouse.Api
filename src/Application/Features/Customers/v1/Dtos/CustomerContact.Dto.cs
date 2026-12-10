namespace ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Dtos;

public class CustomerContactDto
{
    public Guid ContactId { get; set; }
    public string Name { get; set; } = null!;
    public string? Position { get; set; }
    public bool IsPrimary { get; set; }
    public List<CustomerContactPhoneDto> Phones { get; set; } = [];
    public List<CustomerContactEmailDto> Emails { get; set; } = [];
}

public class CustomerContactPhoneDto
{
    public string Number { get; set; } = null!;
    public string? Label { get; set; }
}

public class CustomerContactEmailDto
{
    public string Email { get; set; } = null!;
    public string? Label { get; set; }
}

public class CustomerContactInput
{
    public Guid? ContactId { get; set; }
    public string Name { get; set; } = null!;
    public string? Position { get; set; }
    public bool IsPrimary { get; set; }
    public List<CustomerContactPhoneInput> Phones { get; set; } = [];
    public List<CustomerContactEmailInput> Emails { get; set; } = [];
}

public class CustomerContactPhoneInput
{
    public string Number { get; set; } = null!;
    public string? Label { get; set; }
}

public class CustomerContactEmailInput
{
    public string Email { get; set; } = null!;
    public string? Label { get; set; }
}
