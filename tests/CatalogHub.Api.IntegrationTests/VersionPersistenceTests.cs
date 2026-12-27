using CatalogHub.Domain.Entities;
using CatalogHub.Domain.Enums;
using CatalogHub.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using Xunit;

namespace CatalogHub.Api.IntegrationTests;

public sealed class VersionPersistenceTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    [Fact]
    public void Synchronous_save_advances_the_brand_version_only_when_data_changes()
    {
        using var db = CreateContext(fixture.ConnectionString);
        var brand = new Brand(Guid.NewGuid(), "Original", "sync-brand", null, DateTime.UtcNow);
        db.Brands.Add(brand);
        db.SaveChanges();
        brand.UpdateDetails("Updated", "sync-brand", null, DateTime.UtcNow);
        db.SaveChanges();
        Assert.Equal(0, db.SaveChanges());
        db.Entry(brand).Reload();
        Assert.Equal(2L, brand.Version);
    }

    [Fact]
    public async Task Upgrade_preserves_rows_and_separates_legacy_brand_tags_from_new_versions()
    {
        var settings = new NpgsqlConnectionStringBuilder(fixture.ConnectionString) { SearchPath = "version_upgrade" };
        await using var db = CreateContext(settings.ConnectionString);
        await db.Database.ExecuteSqlRawAsync("CREATE SCHEMA version_upgrade");
        var migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync("UniqueProductSlug");
        var brandId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO "Brands" ("Id", "Name", "Slug", "CreatedAt")
            VALUES ({brandId}, 'Legacy', 'legacy', now());
            INSERT INTO "Products" ("Id", "BrandId", "Name", "Slug", "CreatedAt")
            VALUES ({productId}, {brandId}, 'Laptop', 'laptop', now());
            """);

        var script = migrator.GenerateScript("UniqueProductSlug", "ApplicationManagedVersions");
        await db.Database.ExecuteSqlRawAsync(script);
        var brand = await db.Brands.SingleAsync(b => b.Id == brandId);
        var product = await db.Products.SingleAsync(p => p.Id == productId);
        Assert.True(brand.Version > uint.MaxValue);
        Assert.Equal(brand.Id, product.BrandId);
        Assert.Equal(1L, product.Version);
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO "Brands" ("Id", "Name", "Slug", "CreatedAt")
            VALUES (gen_random_uuid(), 'New', 'new', now())
            """);
        Assert.Equal(1L, await db.Brands.Where(b => b.Slug == "new").Select(b => b.Version).SingleAsync());

        await migrator.MigrateAsync("UniqueProductSlug");
        Assert.True(await db.Brands.AnyAsync(b => b.Id == brandId && b.Name == "Legacy"));
        Assert.True(await db.Products.AnyAsync(p => p.Id == productId && p.BrandId == brandId));
    }

    [Fact]
    public async Task Product_version_changes_once_per_write_and_blocks_stale_updates_and_deletes()
    {
        await using var db = CreateContext(fixture.ConnectionString);
        var now = DateTime.UtcNow;
        var brand = new Brand(Guid.NewGuid(), "Brand", "brand", null, now);
        var product = new Product(Guid.NewGuid(), brand.Id, null, null, "Laptop", "laptop",
            null, null, null, ProductStatus.Draft, null, null, now);
        db.Brands.Add(brand);
        db.Products.Add(product);
        await db.SaveChangesAsync();
        Assert.Equal(1L, product.Version);
        product.UpdateBrand(brand.Id, now);
        Assert.Equal(0, await db.SaveChangesAsync());
        Assert.Equal(1L, product.Version);

        await using var other = CreateContext(fixture.ConnectionString);
        var stale = await other.Products.SingleAsync(p => p.Id == product.Id);
        product.UpdateDetails("Renamed", "renamed", null, null, null, null, null, now);
        product.ChangeStatus(ProductStatus.Published, now);
        await db.SaveChangesAsync();
        Assert.Equal(2L, product.Version);
        Assert.Equal(1L, brand.Version);

        stale.ChangeStatus(ProductStatus.Archived, now);
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => other.SaveChangesAsync());
        other.Products.Remove(stale);
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => other.SaveChangesAsync());
        await db.Entry(product).ReloadAsync();
        Assert.Equal(ProductStatus.Published, product.Status);
        Assert.Equal(2L, product.Version);
    }

    private static AppDbContext CreateContext(string connectionString) =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(connectionString).Options);
}
