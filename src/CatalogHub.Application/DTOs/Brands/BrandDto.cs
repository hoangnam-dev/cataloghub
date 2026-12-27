using System.Text.Json.Serialization;

namespace CatalogHub.Application.DTOs.Brands;

public sealed class BrandDto
{
    public Guid Id { get; init; }
    public required string Name { get; init; }
    public required string Slug { get; init; }
    public string? Description { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? UpdatedAt { get; init; }

    [JsonIgnore]
    public long Version { get; init; }
}
