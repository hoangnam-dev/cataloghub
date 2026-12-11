using CatalogHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CatalogHub.Application.Interfaces;

public interface IApplicationDbContext
{
    DbSet<Product> Products { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
