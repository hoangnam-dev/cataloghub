using CatalogHub.Application.DTOs;
using CatalogHub.Application.DTOs.Products;
using System;
using System.Collections.Generic;
using System.Text;

namespace CatalogHub.Application.Interfaces.Services
{
    public interface IProductService
    {
        Task<IEnumerable<ProductDto>> GetAllAsync();
        Task<ProductDto?> GetByIdAsync(Guid id);
        Task<ProductDto> AddAsync(ProductCreateDto productCreate);
        Task<bool> UpdateAsync(Guid id, ProductUpdateDto productUpdate);
        Task<bool> DeleteAsync(Guid id);
    }
}
