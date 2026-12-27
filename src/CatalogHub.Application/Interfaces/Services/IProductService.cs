using CatalogHub.Application.Common.Pagination;
using CatalogHub.Application.Common.Results;
using CatalogHub.Application.DTOs;
using CatalogHub.Application.DTOs.Products;

namespace CatalogHub.Application.Interfaces.Services;

public interface IProductService
{
    // Retrieves a paginated list of products for the storefront based on the provided query parameters
    Task<PagedResult<ProductListItem>> GetStorefrontListAsync(ProductQuery query, CancellationToken cancellationToken);
    Task<ProductDetailDto?> GetStorefrontBySlugAsync(string slug, CancellationToken cancellationToken);

    // Retrieves a paginated list of products for the admin based on the provided query parameters
    Task<PagedResult<ProductListItem>> GetListAsync(ProductQuery query, CancellationToken cancellationToken);
    Task<ProductDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<ProductDto> AddAsync(ProductCreateDto productCreate, CancellationToken cancellationToken);
    Task<ChangeResult> UpdateAsync(Guid id, ProductUpdateDto productUpdate, long version, CancellationToken cancellationToken);
    Task<ChangeResult> DeleteAsync(Guid id, long version, CancellationToken cancellationToken);
}
