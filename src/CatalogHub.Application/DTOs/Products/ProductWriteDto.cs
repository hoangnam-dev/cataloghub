using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using CatalogHub.Application.Validations;
using CatalogHub.Domain.Entities;
using CatalogHub.Domain.Enums;

namespace CatalogHub.Application.DTOs.Products;

public abstract class ProductWriteDto
{
    [NotEmptyGuid]
    public required Guid BrandId { get; init; }
    [NotEmptyGuid]
    public Guid? DefaultVariantId { get; init; }
    [NotEmptyGuid]
    public Guid? WarrantyPolicyId { get; init; }

    [Required, MaxLength(Product.NameMaxLength)]
    [NoNullCharacters]
    public required string Name { get; init; }

    [Required, MaxLength(Product.SlugMaxLength)]
    [NoNullCharacters]
    public required string Slug { get; init; }

    [MaxLength(Product.ModelMaxLength)]
    [NoNullCharacters]
    public string? Model { get; init; }

    [NoNullCharacters]
    public string? ShortDescription { get; init; }

    [NoNullCharacters]
    public string? Description { get; init; }

    [MaxLength(Product.SeoTitleMaxLength)]
    [NoNullCharacters]
    public string? SeoTitle { get; init; }

    [MaxLength(Product.SeoDescriptionMaxLength)]
    [NoNullCharacters]
    public string? SeoDescription { get; init; }
}