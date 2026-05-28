using GameLeaderboard.Infrastructure.DTOs;
using Microsoft.EntityFrameworkCore;

namespace GameLeaderboard.Infrastructure.Pagination;

public static class PagedResultExtensions
{
    public static async Task<PagedResult<T>> ToPagedResponseAsync<T>(
        this IQueryable<T> query,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        if(page < 1) page = 1;
        if(pageSize < 1) pageSize = 20;
        if(pageSize > 100) pageSize = 100;

        var totalCount = await query.CountAsync(ct);

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var totalPages = (int)Math.Ceiling(totalCount / (double) pageSize);

        return new PagedResult<T>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = totalPages
        };
    }
}