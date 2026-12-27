namespace CatalogHub.Application.DTOs.Products;

public sealed record ProductListItem(
    Guid Id,
    string Name,
    string Slug
);