using System.Text.Json;

using ERP.Core.Application.Commons.Interfaces.AWS;
using ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Dtos;

using CustomerAttachment = ERP.Core.Database.Domain.Entities.Catalogs.CustomerAttachment;

namespace ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Helpers;

public static class CustomerAttachmentHelper
{
    private const string Module = "Company";
    private const string Section = "Customers";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true
    };

    public static List<CustomerAttachment> Deserialize(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return [];

        try
        {
            return JsonSerializer.Deserialize<List<CustomerAttachment>>(json, JsonOptions) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    public static string Serialize(List<CustomerAttachment> attachments)
        => JsonSerializer.Serialize(attachments, JsonOptions);

    public static async Task<CustomerAttachment> UploadAsync(IS3StorageService s3StorageService, CustomerAttachmentInput input,
        Guid userId, CancellationToken cancellationToken)
    {
        var isDocument = string.Equals(input.FileType, "document", StringComparison.OrdinalIgnoreCase);
        var base64 = StripDataUrlPrefix(input.FileBase64);

        byte[] bytes;

        try
        {
            bytes = Convert.FromBase64String(base64);
        }
        catch (FormatException)
        {
            throw new ArgumentException("El archivo adjunto no tiene un formato Base64 válido.", nameof(input.FileBase64));
        }

        if (bytes.Length == 0)
            throw new ArgumentException("El archivo adjunto está vacío.", nameof(input.FileBase64));

        string url;
        string? contentType;

        if (isDocument)
        {
            await using var stream = new MemoryStream(bytes);
            url = await s3StorageService.UploadPdfAsync(Module, Section, stream, input.FileName!);
            contentType = "application/pdf";
        }
        else
        {
            url = await s3StorageService.UploadImageAsync(Module, Section, base64, cancellationToken);
            contentType = GetImageContentType(input.FileName!);
        }

        return new CustomerAttachment
        {
            AttachmentId = Guid.NewGuid(),
            FileName = input.FileName!,
            FileUrl = url,
            FileType = isDocument ? "document" : "image",
            ContentType = contentType,
            SizeBytes = bytes.Length,
            UploadedAt = DateTime.UtcNow,
            UploadedByUserId = userId
        };
    }

    public static string StripDataUrlPrefix(string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
            return string.Empty;

        var commaIndex = content.IndexOf(',');

        if (content.StartsWith("data:", StringComparison.OrdinalIgnoreCase) && commaIndex >= 0)
            return content[(commaIndex + 1)..];

        return content;
    }

    private static string? GetImageContentType(string fileName)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();

        return extension switch
        {
            ".png" => "image/png",
            ".webp" => "image/webp",
            ".gif" => "image/gif",
            _ => "image/jpeg"
        };
    }
}
