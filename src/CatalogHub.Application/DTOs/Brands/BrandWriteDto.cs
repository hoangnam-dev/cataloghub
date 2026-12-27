using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using CatalogHub.Application.Validations;
using CatalogHub.Domain.Entities;

namespace CatalogHub.Application.DTOs.Brands;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class BrandWriteDto
{
    [Required, MaxLength(Brand.NameMaxLength)]
    [NoNullCharacters]
    public required string Name { get; init; }

    [Required, MaxLength(Brand.SlugMaxLength)]
    [NoNullCharacters]
    public required string Slug { get; init; }

    [NoNullCharacters]
    public string? Description { get; init; }
}
