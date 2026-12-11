using AutoMapper;
using CatalogHub.Application.DTOs;
using CatalogHub.Application.DTOs.Products;
using CatalogHub.Application.Interfaces;
using Microsoft.EntityFrameworkCore;
using CatalogHub.Application.Interfaces.Services;
using CatalogHub.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace CatalogHub.Application.Services
{
    public class ProductService(IApplicationDbContext context, IMapper mapper) : IProductService
    {
        public async Task<IEnumerable<ProductDto>> GetAllAsync()
        {
            return await mapper.ProjectTo<ProductDto>(context.Products.AsNoTracking()).ToListAsync();
        }

        public async Task<ProductDto?> GetByIdAsync(Guid id)
        {
            var query = context.Products.AsNoTracking().Where(product => product.Id == id);
            return await mapper.ProjectTo<ProductDto>(query).SingleOrDefaultAsync();
        }

        public async Task<ProductDto> AddAsync(ProductCreateDto productCreate)
        {
            var product = mapper.Map<Product>(productCreate);
            
            context.Products.Add(product);
            
            var result = await context.SaveChangesAsync();
            if (result <= 0)
                throw new Exception("Failed to save product");
            
            return mapper.Map<ProductDto>(product);
        }

        public async Task<bool> UpdateAsync(Guid id, ProductUpdateDto productUpdate)
        {
            var product = await context.Products.SingleOrDefaultAsync(p => p.Id == id);
            if (product is null) return false;

            mapper.Map(productUpdate, product);

            // product.UpdatedAt = DateTime.UtcNow;
            
            var result = await context.SaveChangesAsync();
            return result > 0;
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            var product = await context.Products.SingleOrDefaultAsync(p => p.Id == id);
            if(product is null) return false;

            context.Products.Remove(product);

            var result = await context.SaveChangesAsync();
            return result > 0;
        }
    }
}
