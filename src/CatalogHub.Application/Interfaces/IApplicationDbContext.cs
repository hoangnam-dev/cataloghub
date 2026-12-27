using CatalogHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CatalogHub.Application.Interfaces;

public interface IApplicationDbContext
{
    DbSet<Product> Products { get; }
    DbSet<Brand> Brands { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
