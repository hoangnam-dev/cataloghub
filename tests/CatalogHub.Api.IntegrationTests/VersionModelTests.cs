using CatalogHub.Domain.Entities;
using CatalogHub.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Xunit;

namespace CatalogHub.Api.IntegrationTests;

public sealed class VersionModelTests
{
    [Theory]
    [InlineData(typeof(Brand))]
    [InlineData(typeof(Product))]
    public void Version_is_an_application_managed_bigint(Type entity)
    {
        using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql().Options);
        var version = db.Model.FindEntityType(entity)!.GetProperty("Version");

        Assert.Equal(typeof(long), version.ClrType);
        Assert.Equal("bigint", version.GetColumnType());
        Assert.True(version.IsConcurrencyToken);
        Assert.Equal(ValueGenerated.OnAdd, version.ValueGenerated);
        Assert.Equal(1L, version.GetDefaultValue());
    }
}
