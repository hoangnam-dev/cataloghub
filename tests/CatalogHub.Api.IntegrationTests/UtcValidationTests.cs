using CatalogHub.Domain.Entities;
using CatalogHub.Domain.Enums;
using Xunit;

namespace CatalogHub.Api.IntegrationTests;

public sealed class UtcValidationTests
{
    [Theory]
    [InlineData(0L, DateTimeKind.Unspecified)]
    [InlineData(0L, DateTimeKind.Utc)]
    [InlineData(1L, DateTimeKind.Local)]
    [InlineData(1L, DateTimeKind.Unspecified)]
    public void Invalid_timestamps_are_rejected_before_mutating_brand_or_product(long ticks, DateTimeKind kind)
    {
        var invalid = new DateTime(ticks, kind);
        var brandId = Guid.NewGuid();
        Brand CreateBrand(DateTime time) => new(brandId, "Brand", "brand", null, time);
        Product CreateProduct(DateTime time) => new(Guid.NewGuid(), brandId, null, null, "Item", "item",
            null, null, null, ProductStatus.Draft, null, null, time);

        Assert.Throws<ArgumentException>("createdAt", () => CreateBrand(invalid));
        Assert.Throws<ArgumentException>("createdAt", () => CreateProduct(invalid));

        var brand = CreateBrand(DateTime.UnixEpoch);
        var product = CreateProduct(DateTime.UnixEpoch);
        Assert.Throws<ArgumentException>("nowUtc", () => brand.UpdateDetails("New", "new", null, invalid));
        Assert.Throws<ArgumentException>("nowUtc", () =>
            product.UpdateDetails("New", "new", null, null, null, null, null, invalid));
        Assert.Throws<ArgumentException>("nowUtc", () => product.ChangeStatus(ProductStatus.Published, invalid));
        Assert.Throws<ArgumentException>("nowUtc", () => product.UpdateBrand(Guid.NewGuid(), invalid));
        Assert.Throws<ArgumentException>("nowUtc", () => product.UpdateDefaultVariant(Guid.NewGuid(), invalid));
        Assert.Throws<ArgumentException>("nowUtc", () => product.UpdateWarrantyPolicy(Guid.NewGuid(), invalid));

        Assert.Equal("Brand", brand.Name);
        Assert.Equal("brand", brand.Slug);
        Assert.Null(brand.UpdatedAt);
        Assert.Equal("Item", product.Name);
        Assert.Equal("item", product.Slug);
        Assert.Equal(brandId, product.BrandId);
        Assert.Null(product.DefaultVariantId);
        Assert.Null(product.WarrantyPolicyId);
        Assert.Equal(ProductStatus.Draft, product.Status);
        Assert.Null(product.PublishedAt);
        Assert.Null(product.UpdatedAt);
    }
}
