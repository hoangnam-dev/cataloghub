using CatalogHub.Domain.Entities;
using CatalogHub.Application.Interfaces;
using Microsoft.EntityFrameworkCore;
using CatalogHub.Domain.Interfaces;

namespace CatalogHub.Infrastructure.Data
{
    public class AppDbContext : DbContext, IApplicationDbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Product> Products { get; set; } = null!;
        public DbSet<Brand> Brands => Set<Brand>();

        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            UpdateVersions();
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            UpdateVersions();
            try
            {
                return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
            }
            catch (DbUpdateException ex) when (DatabaseExceptionMapper.Map(ex) is { } conflict)
            {
                throw conflict;
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.ApplyConfiguration(new BrandConfiguration());
            modelBuilder.ApplyConfiguration(new ProductConfiguration());
        }

        private void UpdateVersions()
        {
            var entries = ChangeTracker.Entries<IVersionedEntity>()
                .Where(entry => entry.State == EntityState.Modified);

            foreach (var entry in entries)
            {
                var version = entry.Property(e => e.Version);
                version.CurrentValue = checked(version.OriginalValue + 1);
            }
        }
    }
}
