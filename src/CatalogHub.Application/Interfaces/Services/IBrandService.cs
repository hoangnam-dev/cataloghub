using CatalogHub.Application.Common.Pagination;
using CatalogHub.Application.Common.Results;
using CatalogHub.Application.DTOs.Brands;

namespace CatalogHub.Application.Interfaces.Services;

public interface IBrandService
{
    // Retrieves a paginated list of brands for the storefront based on the provided query parameters
    Task<PagedResult<BrandListItem>> GetStorefrontListAsync(BrandListQuery query, CancellationToken cancellationToken);
    Task<BrandDto?> GetStorefrontBySlugAsync(string slug, CancellationToken cancellationToken);

    // Retrieves a paginated list of brands based on the provided query parameters
    Task<PagedResult<BrandListItem>> GetListAsync(BrandListQuery query, CancellationToken cancellationToken);
    Task<BrandDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<BrandDto> AddAsync(BrandWriteDto input, CancellationToken cancellationToken);
    Task<ChangeResult> UpdateAsync(Guid id, BrandWriteDto input, long expectedVersion, CancellationToken cancellationToken);
    Task<ChangeResult> DeleteAsync(Guid id, long expectedVersion, CancellationToken cancellationToken);
}
