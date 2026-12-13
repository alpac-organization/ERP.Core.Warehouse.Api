using System.Text.Json;
using ERP.Core.Application.Commons.Utils;
using ERP.Core.Database.Domain.Entities.Inventory;
using ERP.Core.Warehouse.Api.Application.Features.InventoryEntries.v1.Dtos;

namespace ERP.Core.Warehouse.Api.Application.Helpers.Inventory;

public static class InventoryOutputEvidenceHelper
{
    private sealed class InventoryOutputObservationsPayload
    {
        public string? ApprovalObservations { get; set; }
        public List<EntryEvidenceImage> EvidenceImages { get; set; } = [];
    }

    public static string Serialize(string? existingObservations, List<EntryEvidenceImage> evidenceImages)
    {
        var approvalObservations = ExtractObservations(existingObservations);
        var payload = new InventoryOutputObservationsPayload
        {
            ApprovalObservations = approvalObservations,
            EvidenceImages = evidenceImages
        };

        return JsonSerializer.Serialize(payload, JsonManager.SnakeCaseOptions);
    }

    public static string? ExtractObservations(string? rawObservations)
    {
        if (string.IsNullOrWhiteSpace(rawObservations))
        {
            return rawObservations;
        }

        var trimmed = rawObservations.Trim();
        if (!trimmed.StartsWith('{'))
        {
            return rawObservations;
        }

        try
        {
            var payload = JsonSerializer.Deserialize<InventoryOutputObservationsPayload>(
                trimmed,
                JsonManager.SnakeCaseOptions);

            return payload?.ApprovalObservations;
        }
        catch (JsonException)
        {
            return rawObservations;
        }
    }

    public static List<InventoryEntryEvidenceImageDto> ExtractEvidenceImages(string? rawObservations)
    {
        if (string.IsNullOrWhiteSpace(rawObservations))
        {
            return [];
        }

        var trimmed = rawObservations.Trim();
        if (!trimmed.StartsWith('{'))
        {
            return [];
        }

        try
        {
            var payload = JsonSerializer.Deserialize<InventoryOutputObservationsPayload>(
                trimmed,
                JsonManager.SnakeCaseOptions);

            return [.. (payload?.EvidenceImages ?? [])
                .Where(img => !string.IsNullOrWhiteSpace(img.ImageUrl))
                .Select(img => new InventoryEntryEvidenceImageDto
                {
                    ImageId = img.ImageId,
                    ImageUrl = img.ImageUrl
                })];
        }
        catch (JsonException)
        {
            return [];
        }
    }
}
