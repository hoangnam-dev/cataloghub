using System.Text.Json.Serialization;
using CatalogHub.Application.DTOs.Brands;

namespace CatalogHub.Application.DTOs.Products;

public class ProductDetailDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null!;
    public string Slug { get; set; } = null!;
    public string? Model{get; set;}
    public string? ShortDescription { get; set; }
    public string? Description{get; set;}
    public string? SeoTitle { get; set; }
    public string? SeoDescription { get; set; }
    [JsonIgnore]
    public long Version { get; init; }
    public BrandListItem Brand { get; set; } = null!;
}