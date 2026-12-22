using System.Text.Json;

using ERP.Core.Database.Domain.Entities.Operations;
using ERP.Core.Database.Domain.Enums;
using ERP.Core.Warehouse.Api.Application.Features.Assignments.v1.Commands.Operational;

namespace ERP.Core.Warehouse.Api.Application.Helpers.Assignments;

public static class AssignmentCompletenessHelper
{
    private static readonly JsonSerializerOptions SnakeCaseOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    public static bool IsOperationalOrderInfoComplete(OperationalOrder order)
        => !string.IsNullOrWhiteSpace(order.DocumentNumber)
        && !string.IsNullOrWhiteSpace(order.ShippingCompany)
        && !string.IsNullOrWhiteSpace(order.Sender)
        && order.BillingMode.HasValue;

    public static bool HasCrewConflict(CreateAssignmentMerchandiseCommand command)
        => command.Collaborators is { Count: > 0 }
        && command.OutsourcedCrews is { Count: > 0 };

    public static bool HasMachineryConflict(CreateAssignmentMerchandiseCommand command)
        => command.EquipmentId.HasValue
        && command.OutsourcedMachineries is { Count: > 0 };

    public static bool HasCrewConflict(AssignmentMerchandise merchandise)
        => merchandise.Collaborators.Any(c => c.IsActive && c.DeletedAt == null)
        && (DeserializeOutsourcedResource(merchandise.AdditionalData)?.OutsourcedCrews is { Count: > 0 });

    public static bool HasMachineryConflict(AssignmentMerchandise merchandise)
        => merchandise.EquipmentId.HasValue
        && (DeserializeOutsourcedResource(merchandise.AdditionalData)?.OutsourcedMachineries is { Count: > 0 });

    public static bool IsMerchandiseComplete(CreateAssignmentMerchandiseCommand command)
        => command.WarehouseId.HasValue
        && HasCollaborators(command)
        && HasEquipment(command);

    public static bool IsMerchandiseComplete(AssignmentMerchandise merchandise)
        => merchandise.WarehouseId.HasValue
        && HasCollaborators(merchandise)
        && HasEquipment(merchandise);

    public static AssignmentOperationalStatus GetMerchandiseStatus(CreateAssignmentMerchandiseCommand command)
        => IsMerchandiseComplete(command)
            ? AssignmentOperationalStatus.AsignCompleted
            : AssignmentOperationalStatus.Pending;

    public static AssignmentOperationalStatus GetAssignmentStatus(CreateAssignmentCommand command)
    {
        var merchandises = command.Merchandises ?? [];

        return merchandises.Count > 0 && merchandises.All(IsMerchandiseComplete)
            ? AssignmentOperationalStatus.AsignCompleted
            : AssignmentOperationalStatus.Pending;
    }

    public static AssignmentOperationalStatus ResolveMerchandiseStatus(
        CreateAssignmentMerchandiseCommand command, bool isOperationalOrderInfoComplete)
        => isOperationalOrderInfoComplete
            ? GetMerchandiseStatus(command)
            : AssignmentOperationalStatus.Pending;

    public static AssignmentOperationalStatus ResolveAssignmentStatus(
        CreateAssignmentCommand command, bool isOperationalOrderInfoComplete)
        => isOperationalOrderInfoComplete
            ? GetAssignmentStatus(command)
            : AssignmentOperationalStatus.Pending;

    public static bool HasCollaborators(CreateAssignmentMerchandiseCommand command)
        => command.Collaborators is { Count: > 0 }
        || command.HasOutsourcedCrew
        || command.OutsourcedCrews is { Count: > 0 };

    public static bool HasEquipment(CreateAssignmentMerchandiseCommand command)
        => command.EquipmentId.HasValue
        || command.HasOutsourcedMachinery
        || command.OutsourcedMachineries is { Count: > 0 };

    public static void NormalizeCollections(CreateAssignmentCommand command)
    {
        command.Merchandises ??= [];

        foreach (var merchandise in command.Merchandises)
        {
            merchandise.Collaborators ??= [];
            merchandise.OutsourcedCrews ??= [];
            merchandise.OutsourcedMachineries ??= [];
        }
    }

    public static void RecomputeStatuses(AssignmentOperational assignment, bool isOperationalOrderInfoComplete)
    {
        var activeMerchandises = assignment.AssignmentMerchandises
            .Where(m => m.IsActive && m.DeletedAt == null)
            .ToList();

        if (!isOperationalOrderInfoComplete)
        {
            if (CanRecompute(assignment.Status))
                assignment.Status = AssignmentOperationalStatus.Pending;

            foreach (var merchandise in activeMerchandises.Where(m => CanRecompute(m.Status)))
                merchandise.Status = AssignmentOperationalStatus.Pending;

            return;
        }

        foreach (var merchandise in activeMerchandises.Where(m => CanRecompute(m.Status)))
        {
            merchandise.Status = IsMerchandiseComplete(merchandise)
                ? AssignmentOperationalStatus.AsignCompleted
                : AssignmentOperationalStatus.Pending;
        }

        if (CanRecompute(assignment.Status))
        {
            assignment.Status = activeMerchandises.Count > 0 && activeMerchandises.All(IsMerchandiseComplete)
                ? AssignmentOperationalStatus.AsignCompleted
                : AssignmentOperationalStatus.Pending;
        }
    }

    private static bool HasCollaborators(AssignmentMerchandise merchandise)
        => merchandise.Collaborators.Any(c => c.IsActive && c.DeletedAt == null)
        || (DeserializeOutsourcedResource(merchandise.AdditionalData)?.OutsourcedCrews is { Count: > 0 });

    private static bool HasEquipment(AssignmentMerchandise merchandise)
        => merchandise.EquipmentId.HasValue
        || (DeserializeOutsourcedResource(merchandise.AdditionalData)?.OutsourcedMachineries is { Count: > 0 });

    private static bool CanRecompute(AssignmentOperationalStatus status)
        => status is AssignmentOperationalStatus.None
            or AssignmentOperationalStatus.Pending
            or AssignmentOperationalStatus.AsignCompleted;

    private static OutsourcedResource? DeserializeOutsourcedResource(string? additionalData)
    {
        if (string.IsNullOrWhiteSpace(additionalData))
            return null;

        try
        {
            var data = JsonSerializer.Deserialize<AdditionalDataAssingmentMerchandise>(
                additionalData, SnakeCaseOptions);

            return data?.OutsourcedResource?.FirstOrDefault();
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
