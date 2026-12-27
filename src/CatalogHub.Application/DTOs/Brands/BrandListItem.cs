namespace CatalogHub.Application.DTOs.Brands;

public sealed record BrandListItem(
    Guid Id,
    string Name,
    string Slug
);
