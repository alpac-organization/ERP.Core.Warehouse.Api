using Microsoft.EntityFrameworkCore;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

namespace ERP.Core.Warehouse.Api.Application.Helpers.Inventory;

public static class FuelRequestSharedHelper
{
    public static async Task<(decimal? PreviousMileage, decimal? PreviousEngineHours)> GetPreviousFuelRequestReadingsAsync(
        IUnitOfWork unitOfWork,
        Guid equipmentId,
        Guid currentRequestId,
        DateTime currentCreatedAt,
        CancellationToken ct)
    {
        var previous = await unitOfWork.InventoryOutputRequestItems.Entities
            .AsNoTracking()
            .Where(item => item.EquipmentId == equipmentId
                      && item.IsActive
                      && item.DeletedAt == null
                      && item.InventoryOutputRequest.DeletedAt == null
                      && item.InventoryOutputRequest.RequestType == OutputRequestType.Fuel
                      && item.InventoryOutputRequestId != currentRequestId
                      && (item.InventoryOutputRequest.CreatedAt < currentCreatedAt
                          || (item.InventoryOutputRequest.CreatedAt == currentCreatedAt && item.InventoryOutputRequestId < currentRequestId)))
            .OrderByDescending(item => item.InventoryOutputRequest.CreatedAt)
            .ThenByDescending(item => item.InventoryOutputRequestId)
            .Select(item => new { item.MileageKm, item.EngineHours })
            .FirstOrDefaultAsync(ct);

        return (previous?.MileageKm, previous?.EngineHours);
    }
}
