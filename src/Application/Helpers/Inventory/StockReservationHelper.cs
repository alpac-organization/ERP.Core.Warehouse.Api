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

        var reserved = await unitOfWork.InventoryOutputRequestItems.Entities
            .AsNoTracking()
            .Where(item =>
                item.DeletedAt == null &&
                item.IsActive &&
                productStockIds.Contains(item.ProductStockId) &&
                item.InventoryOutputRequest.DeletedAt == null &&
                item.InventoryOutputRequest.OutflowStatus != OutflowStatus.Annuled &&
                item.InventoryOutputRequest.OutflowStatus != OutflowStatus.DispatchCancelled &&
                (item.InventoryOutputRequest.InventoryOutput == null ||
                 (item.InventoryOutputRequest.InventoryOutput.DeletedAt == null &&
                  item.InventoryOutputRequest.InventoryOutput.Status != InventoryOutputsStatus.Dispatched &&
                  item.InventoryOutputRequest.InventoryOutput.Status != InventoryOutputsStatus.Rejected)))
            .GroupBy(item => item.ProductStockId)
            .Select(group => new
            {
                ProductStockId = group.Key,
                Quantity = group.Sum(item => item.RequestedQuantity)
            })
            .ToListAsync(ct);

        foreach (var entry in reserved)
        {
            result[entry.ProductStockId] = entry.Quantity;
        }

        return result;
    }
}
