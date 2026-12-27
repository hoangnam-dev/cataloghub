using CatalogHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CatalogHub.Infrastructure.Data;

internal sealed class BrandConfiguration : IEntityTypeConfiguration<Brand>
{
    internal const string ProductForeignKey = "FK_Products_Brands_BrandId";

    public void Configure(EntityTypeBuilder<Brand> builder)
    {
        builder.Property(b => b.Name).HasMaxLength(Brand.NameMaxLength);
        builder.Property(b => b.Slug).HasMaxLength(Brand.SlugMaxLength);
        builder.HasIndex(b => b.Slug).IsUnique();
        builder.Property(b => b.Version)
            .HasDefaultValue(1L)
            .IsConcurrencyToken();
        builder.HasMany<Product>().WithOne()
            .HasForeignKey(p => p.BrandId)
            .HasConstraintName(ProductForeignKey)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
