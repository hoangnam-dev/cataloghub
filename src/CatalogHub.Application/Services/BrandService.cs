using AutoMapper;
using CatalogHub.Application.Common.Pagination;
using CatalogHub.Application.Common.Persistence;
using CatalogHub.Application.Common.Results;
using CatalogHub.Application.Common.Time;
using CatalogHub.Application.DTOs.Brands;
using CatalogHub.Application.Interfaces;
using CatalogHub.Application.Interfaces.Services;
using CatalogHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CatalogHub.Application.Services;

public sealed class BrandService(IApplicationDbContext context, IMapper mapper, TimeProvider timeProvider) : IBrandService
{
    public async Task<PagedResult<BrandListItem>> GetStorefrontListAsync(BrandListQuery query, CancellationToken cancellationToken)
    {
        var brands = context.Brands.AsNoTracking();
        if (!string.IsNullOrEmpty(query.Search))
        {
            var term = query.Search.ToLowerInvariant();
            brands = brands.Where(b => b.Name.ToLower().Contains(term) || b.Slug.ToLower().Contains(term));
        }

        var data = await brands
            .OrderBy(b => b.Slug)
            .ToPagedResultAsync(
                query,
                b => new BrandListItem(b.Id, b.Name, b.Slug),
                cancellationToken
            );

        return data;
    }

    public Task<BrandDto?> GetStorefrontBySlugAsync(string slug, CancellationToken cancellationToken)
    {
        var query = context.Brands.AsNoTracking().Where(b => b.Slug == slug);
        return mapper.ProjectTo<BrandDto>(query).SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<PagedResult<BrandListItem>> GetListAsync(BrandListQuery query, CancellationToken cancellationToken)
    {
        var brands = context.Brands.AsNoTracking();
        if (!string.IsNullOrEmpty(query.Search))
        {
            var term = query.Search.ToLowerInvariant();
            brands = brands.Where(b => b.Name.ToLower().Contains(term) || b.Slug.ToLower().Contains(term));
        }

        var data = await brands
            .OrderBy(b => b.Slug)
            .ToPagedResultAsync(
                query,
                b => new BrandListItem(b.Id, b.Name, b.Slug),
                cancellationToken
            );

        return data;
    }

    public Task<BrandDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var query = context.Brands.AsNoTracking().Where(b => b.Id == id);
        return mapper.ProjectTo<BrandDto>(query).SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<BrandDto> AddAsync(BrandWriteDto input, CancellationToken cancellationToken)
    {
        var nowUtc = timeProvider.GetUtcNowMicroseconds();
        var brand = new Brand(Guid.NewGuid(), input.Name, input.Slug, input.Description, nowUtc);
        context.Brands.Add(brand);
        await context.SaveChangesAsync(cancellationToken);
        return mapper.Map<BrandDto>(brand);
    }

    public async Task<ChangeResult> UpdateAsync(Guid id, BrandWriteDto input, long expectedVersion, CancellationToken cancellationToken)
    {
        var brand = await context.Brands.SingleOrDefaultAsync(b => b.Id == id, cancellationToken);
        if (brand is null) return ChangeResult.NotFound;
        if (brand.Version != expectedVersion) return ChangeResult.VersionMismatch;

        
        var nowUtc = timeProvider.GetUtcNowMicroseconds();
        brand.UpdateDetails(input.Name, input.Slug, input.Description, nowUtc);
        return await context.SaveWithConcurrencyAsync(cancellationToken);
    }

    public async Task<ChangeResult> DeleteAsync(Guid id, long expectedVersion, CancellationToken cancellationToken)
    {
        var brand = await context.Brands.SingleOrDefaultAsync(b => b.Id == id, cancellationToken);
        if (brand is null) return ChangeResult.NotFound;
        if (brand.Version != expectedVersion) return ChangeResult.VersionMismatch;

        context.Brands.Remove(brand);
        return await context.SaveWithConcurrencyAsync(cancellationToken);
    }
}
