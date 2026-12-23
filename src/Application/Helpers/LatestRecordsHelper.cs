using Microsoft.EntityFrameworkCore;

namespace ERP.Core.Warehouse.Api.Application.Helpers;

public static class LatestRecordsHelper
{
    public const int DefaultLimit = 250;

    public static async Task<IQueryable<T>> ApplyAsync<T>(
        IQueryable<T> query,
        bool hasUnlimitedFilter,
        int limit,
        CancellationToken cancellationToken) where T : class
    {
        if (hasUnlimitedFilter)
        {
            return query;
        }

        var latestIds = await query
            .OrderByDescending(e => EF.Property<DateTime>(e, "CreatedAt"))
            .Take(limit)
            .Select(e => EF.Property<Guid>(e, "Id"))
            .ToListAsync(cancellationToken);

        return query.Where(e => latestIds.Contains(EF.Property<Guid>(e, "Id")));
    }
}
