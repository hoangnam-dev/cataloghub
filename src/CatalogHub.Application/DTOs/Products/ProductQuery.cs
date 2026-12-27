using System.ComponentModel.DataAnnotations;
using CatalogHub.Application.Common.Pagination;
using CatalogHub.Domain.Entities;

namespace CatalogHub.Application.DTOs.Products;

public sealed class ProductQuery : PaginationQuery
{

    [MaxLength(Product.SlugMaxLength)]
    [RegularExpression(@"[^\x00]*", ErrorMessage = "Search cannot contain null characters.")]
    public string? Search
    {
        get;
        init => field = value?.Trim();
    }
}
