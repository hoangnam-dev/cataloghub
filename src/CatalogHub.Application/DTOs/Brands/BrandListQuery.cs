using System.ComponentModel.DataAnnotations;
using CatalogHub.Application.Common.Pagination;
using CatalogHub.Domain.Entities;

namespace CatalogHub.Application.DTOs.Brands;

public sealed class BrandListQuery : PaginationQuery
{

    [MaxLength(Brand.SlugMaxLength)]
    [RegularExpression(@"[^\x00]*", ErrorMessage = "Search cannot contain null characters.")]
    public string? Search
    {
        get;
        init => field = value?.Trim();
    }
}
