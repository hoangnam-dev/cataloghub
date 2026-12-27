using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace CatalogHub.Application.Common.Pagination;

internal static class PaginationExtensions
{
    public static async Task<PagedResult<TResult>> ToPagedResultAsync<TEntity, TResult>(
        this IOrderedQueryable<TEntity> source,
        PaginationQuery query,
        Expression<Func<TEntity, TResult>> selector,
        CancellationToken cancellationToken
    )
    {
        if(query.Page is < 1 or > PaginationQuery.MaxPage)
        {
            throw new ArgumentOutOfRangeException(nameof(query.Page));
        }
        if(query.PageSize is < 1 or > PaginationQuery.MaxPageSize)
        {
            throw new ArgumentOutOfRangeException(nameof(query.PageSize));
        }

        var totalCount = await source.LongCountAsync(cancellationToken);

        var offset = (query.Page - 1) * query.PageSize;

        if(offset >= totalCount)
        {
            return new PagedResult<TResult>(
                [],
                query.Page,
                query.PageSize,
                totalCount
            );
        }

        var items = await source
            .Skip(offset)
            .Take(query.PageSize)
            .Select(selector)
            .ToListAsync(cancellationToken);

        return new PagedResult<TResult>(
            items,
            query.Page,
            query.PageSize,
            totalCount
        );
    }
}