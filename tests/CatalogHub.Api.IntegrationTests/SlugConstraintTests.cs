using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CatalogHub.Application.Exceptions;
using CatalogHub.Domain.Entities;
using CatalogHub.Domain.Enums;
using CatalogHub.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using Xunit;

namespace CatalogHub.Api.IntegrationTests;

public sealed class SlugConstraintTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    [Fact]
    public async Task Product_slug_is_unique_across_brands_but_independent_of_brand_slug()
    {
        var first = await fixture.CreateBrandAsync("same-slug");
        var second = await fixture.CreateBrandAsync("other-brand");
        var requests = new[] { first, second }.Select(brandId =>
            fixture.Client.PostAsJsonAsync("/api/products", new { brandId, name = "Laptop", slug = "same-slug" }));
        var results = await Task.WhenAll(requests);
        using var success = Assert.Single(results, r => r.StatusCode == HttpStatusCode.Created);
        Assert.NotNull(success.Headers.Location);
        Assert.Equal("\"1\"", success.Headers.ETag?.ToString());
        await ApiAssertions.AssertProblemAsync(Assert.Single(results, r => r.StatusCode == HttpStatusCode.Conflict),
            HttpStatusCode.Conflict, "The product slug is already in use.", "Product conflict");

        await using var db = CreateContext();
        Assert.Equal(1, await db.Products.CountAsync(p => p.Slug == "same-slug"));
    }

    [Fact]
    public async Task Conflicting_product_rename_does_not_overwrite_the_original_slug()
    {
        var brandId = await fixture.CreateBrandAsync("rename-test");
        using var first = await fixture.Client.PostAsJsonAsync("/api/products", new { brandId, name = "Laptop", slug = "one" });
        using var second = await fixture.Client.PostAsJsonAsync("/api/products", new { brandId, name = "Laptop", slug = "two" });
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);

        var uri = second.Headers.Location!;
        var tag = second.Headers.ETag!.ToString();
        await ApiAssertions.AssertProblemAsync(await fixture.WriteAsync(HttpMethod.Put, uri, tag,
            new { brandId, name = "Laptop", slug = "one", status = "Draft" }),
            HttpStatusCode.Conflict, "The product slug is already in use.", "Product conflict");

        using var read = await fixture.Client.GetAsync(uri);
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        Assert.Equal(tag, read.Headers.ETag?.ToString());
        var current = await read.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("two", current.GetProperty("slug").GetString());
    }

    [Fact]
    public async Task Duplicate_brand_primary_key_remains_a_database_error()
    {
        var id = await fixture.CreateBrandAsync("primary-key-test");
        await using var db = CreateContext();
        db.Brands.Add(new Brand(id, "Other", "different-slug", null, DateTime.UtcNow));

        var failure = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());

        Assert.Equal("PK_Brands", Assert.IsType<PostgresException>(failure.InnerException).ConstraintName);
    }

    [Fact]
    public async Task Creating_a_product_with_a_missing_brand_returns_a_resource_conflict()
    {
        await using var db = CreateContext();
        db.Products.Add(new Product(Guid.NewGuid(), Guid.NewGuid(), null, null, "Laptop", "missing-brand",
            null, null, null, ProductStatus.Draft, null, null, DateTime.UtcNow));

        var conflict = await Assert.ThrowsAsync<ResourceConflictException>(() => db.SaveChangesAsync());

        Assert.Equal(nameof(Product), conflict.Resource);
        Assert.Equal("The referenced brand does not exist", conflict.Message);
    }

    [Fact]
    public async Task Upgrade_blocks_duplicate_slugs_without_data_loss_and_can_be_retried_and_rolled_back()
    {
        var settings = new NpgsqlConnectionStringBuilder(fixture.ConnectionString) { SearchPath = "slug_upgrade" };
        await using var db = CreateContext(settings.ConnectionString);
        await db.Database.ExecuteSqlRawAsync("CREATE SCHEMA slug_upgrade");
        var migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync("LinkProductsToBrands");
        var brandId = Guid.NewGuid();
        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO "Brands" ("Id", "Name", "Slug", "CreatedAt") VALUES ({brandId}, 'Old', 'old', now());
            INSERT INTO "Products" ("Id", "BrandId", "Name", "Slug", "CreatedAt")
            VALUES (gen_random_uuid(), {brandId}, 'A', 'dup', now()), (gen_random_uuid(), {brandId}, 'B', 'dup', now());
            """);

        var error = await Assert.ThrowsAsync<PostgresException>(() => migrator.MigrateAsync("UniqueProductSlug"));
        Assert.Equal(PostgresErrorCodes.UniqueViolation, error.SqlState);
        Assert.Equal(2, await db.Products.CountAsync(p => p.Slug == "dup"));

        await db.Database.ExecuteSqlRawAsync("""UPDATE "Products" SET "Slug" = 'fixed' WHERE "Name" = 'B'""");
        await db.Database.ExecuteSqlRawAsync(migrator.GenerateScript("LinkProductsToBrands", "UniqueProductSlug"));
        var duplicate = await Assert.ThrowsAsync<PostgresException>(() =>
            db.Database.ExecuteSqlRawAsync("""UPDATE "Products" SET "Slug" = 'dup' WHERE "Name" = 'B'"""));
        Assert.Equal(PostgresErrorCodes.UniqueViolation, duplicate.SqlState);
        await migrator.MigrateAsync("LinkProductsToBrands");
        Assert.Equal(1, await db.Database.ExecuteSqlRawAsync("""UPDATE "Products" SET "Slug" = 'dup' WHERE "Name" = 'B'"""));
        Assert.Equal(2, await db.Products.CountAsync());
    }

    private AppDbContext CreateContext(string? connection = null) =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(connection ?? fixture.ConnectionString).Options);
}
