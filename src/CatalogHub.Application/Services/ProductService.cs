using AutoMapper;
using CatalogHub.Application.DTOs;
using CatalogHub.Application.DTOs.Products;
using CatalogHub.Application.Interfaces;
using Microsoft.EntityFrameworkCore;
using CatalogHub.Application.Interfaces.Services;
using CatalogHub.Domain.Entities;
using CatalogHub.Application.Common.Results;
using CatalogHub.Application.Common.Persistence;
using CatalogHub.Application.Common.Pagination;
using CatalogHub.Application.Common.Time;
using CatalogHub.Domain.Enums;

namespace CatalogHub.Application.Services
{
    public class ProductService(IApplicationDbContext context, IMapper mapper, TimeProvider timeProvider) : IProductService
    {
        public async Task<PagedResult<ProductListItem>> GetStorefrontListAsync(ProductQuery query, CancellationToken cancellationToken)
        {
            var products = context.Products.Where(p => p.Status == ProductStatus.Published).AsNoTracking();

            if (!string.IsNullOrEmpty(query.Search))
            {
                var term = query.Search.ToLowerInvariant();
                products = products.Where(p => p.Name.ToLower().Contains(term) || p.Slug.ToLower().Contains(term));
            }

            var data = await products
                .OrderBy(p => p.Slug)
                .ToPagedResultAsync(
                    query,
                    p => new ProductListItem(p.Id, p.Name, p.Slug),
                    cancellationToken
                );


            return data;
        }

        public async Task<ProductDetailDto?> GetStorefrontBySlugAsync(string slug, CancellationToken cancellationToken)
        {
            var query = context.Products.AsNoTracking().Where(product => product.Slug == slug && product.Status == ProductStatus.Published);
            return await mapper.ProjectTo<ProductDetailDto>(query).SingleOrDefaultAsync(cancellationToken);
        }

        public async Task<PagedResult<ProductListItem>> GetListAsync(ProductQuery query, CancellationToken cancellationToken)
        {
            var products = context.Products.AsNoTracking();

            if (!string.IsNullOrEmpty(query.Search))
            {
                var term = query.Search.ToLowerInvariant();
                products = products.Where(p => p.Name.ToLower().Contains(term) || p.Slug.ToLower().Contains(term));
            }

            var data = await products
                .OrderBy(p => p.Slug)
                .ToPagedResultAsync(
                    query,
                    p => new ProductListItem(p.Id, p.Name, p.Slug),
                    cancellationToken
                );


            return data;
        }

        public async Task<ProductDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            var query = context.Products.AsNoTracking().Where(product => product.Id == id);
            return await mapper.ProjectTo<ProductDto>(query).SingleOrDefaultAsync(cancellationToken);
        }

        public async Task<ProductDto> AddAsync(ProductCreateDto productCreate, CancellationToken cancellationToken)
        {
            var nowUtc = timeProvider.GetUtcNowMicroseconds();

            var product = new Product(
                id: Guid.NewGuid(),
                brandId: productCreate.BrandId,
                defaultVariantId: productCreate.DefaultVariantId,
                warrantyPolicyId: productCreate.WarrantyPolicyId,
                name: productCreate.Name,
                productCreate.Slug,
                model: productCreate.Model,
                shortDescription: productCreate.ShortDescription,
                description: productCreate.Description,
                status: productCreate.Status,
                seoTitle: productCreate.SeoTitle,
                seoDescription: productCreate.SeoDescription,
                createdAt: nowUtc
            );

            context.Products.Add(product);
            await context.SaveChangesAsync(cancellationToken);

            return mapper.Map<ProductDto>(product);
        }

        public async Task<ChangeResult> UpdateAsync(Guid id, ProductUpdateDto productUpdate, long expectedVersion, CancellationToken cancellationToken)
        {
            var product = await context.Products.SingleOrDefaultAsync(p => p.Id == id, cancellationToken);
            if (product is null) return ChangeResult.NotFound;
            if (product.Version != expectedVersion) return ChangeResult.VersionMismatch;

            var nowUtc = timeProvider.GetUtcNowMicroseconds();

            product.UpdateDetails(
                name: productUpdate.Name,
                slug: productUpdate.Slug,
                model: productUpdate.Model,
                shortDescription: productUpdate.ShortDescription,
                description: productUpdate.Description,
                seoTitle: productUpdate.SeoTitle,
                seoDescription: productUpdate.SeoDescription,
                nowUtc: nowUtc
            );

            product.UpdateBrand(productUpdate.BrandId, nowUtc);
            product.UpdateDefaultVariant(productUpdate.DefaultVariantId, nowUtc);
            product.UpdateWarrantyPolicy(productUpdate.WarrantyPolicyId, nowUtc);
            product.ChangeStatus(productUpdate.Status, nowUtc);

            return await context.SaveWithConcurrencyAsync(cancellationToken);
        }

        public async Task<ChangeResult> DeleteAsync(Guid id, long expectedVersion, CancellationToken cancellationToken)
        {
            var product = await context.Products.SingleOrDefaultAsync(p => p.Id == id, cancellationToken);
            if (product is null) return ChangeResult.NotFound;
            if (product.Version != expectedVersion) return ChangeResult.VersionMismatch;

            context.Products.Remove(product);

            return await context.SaveWithConcurrencyAsync(cancellationToken);
        }
    }
}
