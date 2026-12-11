using CatalogHub.Domain.Entities;
using CatalogHub.Domain.Enums;
using CatalogHub.Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CatalogHub.Infrastructure.Data
{
    public class AppDbContext : DbContext, IApplicationDbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Product> Products { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Product>().Property(product => product.Status)
                .HasConversion<string>()
                .HasMaxLength(30)
                .HasDefaultValue(ProductStatus.Draft);
        }
    }
}
