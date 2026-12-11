using System;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using CatalogHub.Domain.Enums;

namespace CatalogHub.Application.DTOs.Products
{
    public class ProductUpdateDto
    {
        public required Guid BrandId { get; set; }
        public Guid? DefaultVariantId { get; set; }
        public Guid? WarrantyPolicyId { get; set; }

        [Required, MaxLength(300)]
        public required string Name { get; set; }

        [Required, MaxLength(350)]
        public required string Slug { get; set; }

        [MaxLength(150)]
        public string? Model { get; set; }

        public string? ShortDescription { get; set; }
        public string? Description { get; set; }

        [EnumDataType(typeof(ProductStatus))]
        [JsonConverter(typeof(JsonStringEnumConverter<ProductStatus>))]
        public required ProductStatus Status { get; set; }

        [MaxLength(250)]
        public string? SeoTitle { get; set; }

        [MaxLength(500)]
        public string? SeoDescription { get; set; }
    }
}
