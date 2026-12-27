using System.ComponentModel.DataAnnotations;

namespace CatalogHub.Application.Common.Pagination;

public abstract class PaginationQuery
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
    public const int MaxPage = int.MaxValue / MaxPageSize;

    [Range(1, MaxPage)]
    public int Page { get; init; } = 1;
    
    [Range(1, MaxPageSize)]
    public int PageSize { get; init; } = DefaultPageSize;
}