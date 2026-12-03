using Microsoft.EntityFrameworkCore;

using ERP.Core.Database.Domain.Enums;
using ERP.Core.Database.Application.Commons.Interfaces.Repositories;

namespace ERP.Core.Warehouse.Api.Application.Helpers.Inventory;

public static class StockReservationHelper
{
    public static async Task<List<(string Name, string Code, decimal Available, decimal Minimum)>> ReserveStockAsync(
        IUnitOfWork unitOfWork,
        IReadOnlyDictionary<Guid, decimal> reservedByStock,
        CancellationToken ct)
    {
        var lowStockItems = new List<(string Name, string Code, decimal Available, decimal Minimum)>();

        foreach (var (stockId, qty) in reservedByStock)
        {
            var stock = await unitOfWork.ProductStocks.Entities
                .Include(ps => ps.Product)
                .FirstOrDefaultAsync(ps => ps.Id == stockId && ps.DeletedAt == null, ct);

            if (stock is null) continue;

            stock.AvailableQuantity -= qty;

            if (stock.AvailableQuantity <= 0)
                stock.Status = ProductStockStatus.Empty;
            else if (stock.AvailableQuantity <= stock.MinimumStock)
                stock.Status = ProductStockStatus.LowBalance;

            await unitOfWork.ProductStocks.UpdateAsync(stock);

            if (stock.Status is ProductStockStatus.LowBalance or ProductStockStatus.Empty)
            {
                lowStockItems.Add((
                    stock.Product?.ProductName ?? stock.Product?.Code ?? "Producto",
                    stock.Product?.Code ?? "-",
                    stock.AvailableQuantity,
                    stock.MinimumStock));
            }
        }

        return lowStockItems;
    }

    public static async Task RevertStockAsync(
        IUnitOfWork unitOfWork,
        IReadOnlyDictionary<Guid, decimal> revertedByStock,
        CancellationToken ct)
    {
        foreach (var (stockId, qty) in revertedByStock)
        {
            var stock = await unitOfWork.ProductStocks.Entities
                .FirstOrDefaultAsync(ps => ps.Id == stockId && ps.DeletedAt == null, ct);

            if (stock is null) continue;

            stock.AvailableQuantity += qty;

            if (stock.AvailableQuantity <= 0)
                stock.Status = ProductStockStatus.Empty;
            else if (stock.AvailableQuantity <= stock.MinimumStock)
                stock.Status = ProductStockStatus.LowBalance;
            else
                stock.Status = ProductStockStatus.Stable;

            await unitOfWork.ProductStocks.UpdateAsync(stock);
        }
    }

    /// <summary>
    /// Calcula el total de unidades actualmente reservadas por ProductStockId
    /// en solicitudes de insumos y combustible activas que aún no han sido despachadas ni canceladas/rechazadas.
    /// </summary>
    public static async Task<Dictionary<Guid, decimal>> GetReservedQuantitiesByStockAsync(
        IUnitOfWork unitOfWork,
        IReadOnlyCollection<Guid> productStockIds,
        CancellationToken ct)
    {
        var result = new Dictionary<Guid, decimal>();
        if (productStockIds.Count == 0)
        {
            return result;
        }

        var supplyReserved = await unitOfWork.SupplyRequestItems.Entities
            .AsNoTracking()
            .Where(item =>
                item.DeletedAt == null &&
                item.IsActive &&
                productStockIds.Contains(item.ProductStockId) &&
                item.SupplyRequest.DeletedAt == null &&
                item.SupplyRequest.OutflowStatus != OutflowStatus.Annuled &&
                item.SupplyRequest.OutflowStatus != OutflowStatus.DispatchCancelled &&
                (item.SupplyRequest.InventoryOutput == null ||
                 (item.SupplyRequest.InventoryOutput.DeletedAt == null &&
                  item.SupplyRequest.InventoryOutput.Status != InventoryOutputsStatus.Dispatched &&
                  item.SupplyRequest.InventoryOutput.Status != InventoryOutputsStatus.Rejected)))
            .GroupBy(item => item.ProductStockId)
            .Select(group => new
            {
                ProductStockId = group.Key,
                Quantity = group.Sum(item => item.Amount)
            })
            .ToListAsync(ct);

        foreach (var entry in supplyReserved)
        {
            result[entry.ProductStockId] = entry.Quantity;
        }

        var fuelReserved = await unitOfWork.FuelRequests.Entities
            .AsNoTracking()
            .Where(fr =>
                fr.DeletedAt == null &&
                productStockIds.Contains(fr.ProductStockId) &&
                fr.OutflowStatus != OutflowStatus.Annuled &&
                fr.OutflowStatus != OutflowStatus.DispatchCancelled &&
                (fr.InventoryOutput == null ||
                 (fr.InventoryOutput.DeletedAt == null &&
                  fr.InventoryOutput.Status != InventoryOutputsStatus.Dispatched &&
                  fr.InventoryOutput.Status != InventoryOutputsStatus.Rejected)))
            .GroupBy(fr => fr.ProductStockId)
            .Select(group => new
            {
                ProductStockId = group.Key,
                Quantity = group.Sum(fr => fr.RequestedQuantity)
            })
            .ToListAsync(ct);

        foreach (var entry in fuelReserved)
        {
            result[entry.ProductStockId] = result.GetValueOrDefault(entry.ProductStockId) + entry.Quantity;
        }

        return result;
    }
}
