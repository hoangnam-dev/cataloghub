using CatalogHub.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CatalogHub.Api.IntegrationTests;

public sealed class SlugModelTests
{
    [Fact]
    public void Every_entity_with_a_string_slug_has_a_unique_index_on_slug_alone()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql().Options;
        using var db = new AppDbContext(options);

        var missingIndexes = db.Model.GetEntityTypes()
            .Where(entity => entity.FindProperty("Slug")?.ClrType == typeof(string))
            .Where(entity => !entity.GetIndexes().Any(index =>
                index.IsUnique && index.Properties is [{ Name: "Slug" }] && index.GetFilter() is null))
            .Select(entity => entity.Name);

        Assert.Empty(missingIndexes);
    }
}
