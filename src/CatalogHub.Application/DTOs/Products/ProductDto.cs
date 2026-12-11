using System;
using System.Text.Json.Serialization;
using CatalogHub.Domain.Enums;

namespace CatalogHub.Application.DTOs
{
    public class ProductDto
    {
        public Guid Id { get; set; }
        public Guid BrandId { get; set; }
        public Guid? DefaultVariantId { get; set; }
        public Guid? WarrantyPolicyId { get; set; }
        public string Name { get; set; } = null!;
        public string Slug { get; set; } = null!;
        public string? Model { get; set; }
        public string? ShortDescription { get; set; }
        public string? Description { get; set; }

        [JsonConverter(typeof(JsonStringEnumConverter<ProductStatus>))]
        public ProductStatus Status { get; set; } = ProductStatus.Draft;

        public string? SeoTitle { get; set; }
        public string? SeoDescription { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public DateTime? PublishedAt { get; set; }
    }
}
