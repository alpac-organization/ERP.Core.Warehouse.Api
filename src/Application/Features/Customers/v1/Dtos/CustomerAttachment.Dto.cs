namespace ERP.Core.Warehouse.Api.Application.Features.Customers.v1.Dtos;

public class CustomerAttachmentDto
{
    public Guid AttachmentId { get; set; }
    public string FileName { get; set; } = null!;
    public string FileUrl { get; set; } = null!;
    public string FileType { get; set; } = null!;
    public string? ContentType { get; set; }
    public long? SizeBytes { get; set; }
    public DateTime UploadedAt { get; set; }
    public string? UploadedByUserName { get; set; }
}

/// <summary>
///     Adjunto nuevo a subir a S3.
/// </summary>
public class CustomerAttachmentInput
{
    public string FileName { get; set; } = null!;
    public string FileType { get; set; } = null!;
    public string? FileBase64 { get; set; }
}
