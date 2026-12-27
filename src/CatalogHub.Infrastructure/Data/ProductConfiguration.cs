using CatalogHub.Domain.Entities;
using CatalogHub.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CatalogHub.Infrastructure.Data;

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.Property(p => p.Name).HasMaxLength(Product.NameMaxLength);
        builder.Property(p => p.Slug).HasMaxLength(Product.SlugMaxLength);
        builder.HasIndex(p => p.Slug).IsUnique();
        builder.Property(p => p.Model).HasMaxLength(Product.ModelMaxLength);
        builder.Property(p => p.SeoTitle).HasMaxLength(Product.SeoTitleMaxLength);
        builder.Property(p => p.SeoDescription).HasMaxLength(Product.SeoDescriptionMaxLength);
        builder.Property(p => p.Status)
            .HasConversion<string>()
            .HasMaxLength(30)
            .HasDefaultValue(ProductStatus.Draft);
        builder.Property(p => p.Version)
            .HasDefaultValue(1L)
            .IsConcurrencyToken();
    }
}
