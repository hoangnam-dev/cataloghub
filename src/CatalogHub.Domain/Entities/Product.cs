using System;
using CatalogHub.Domain.Enums;

namespace CatalogHub.Domain.Entities
{
    public class Product
    {
        public const int NameMaxLength = 300;
        public const int SlugMaxLength = 350;
        public const int ModelMaxLength = 150;
        public const int SeoTitleMaxLength = 250;
        public const int SeoDescriptionMaxLength = 500;

        private Product()
        {

        }

        public Product(
            Guid id,
            Guid brandId,
            Guid? defaultVariantId,
            Guid? warrantyPolicyId,
            string name,
            string slug,
            string? model,
            string? shortDescription,
            string? description,
            ProductStatus status,
            string? seoTitle,
            string? seoDescription,
            DateTime createdAt
        )
        {
            ValidateDetails(name, slug, model, seoTitle, seoDescription);
            if (!Enum.IsDefined(typeof(ProductStatus), status))
            {
                throw new ArgumentException($"The {nameof(status)} is not a valid value.", nameof(status));
            }
            if (createdAt == default || createdAt.Kind != DateTimeKind.Utc)
            {
                throw new ArgumentException("Creation time must be a valid UTC value.", nameof(createdAt));
            }

            Id = DomainGuard.RequiredGuid(id, nameof(id));
            BrandId = DomainGuard.RequiredGuid(brandId, nameof(brandId));
            if (defaultVariantId.HasValue)
            {
                DefaultVariantId = DomainGuard.RequiredGuid(defaultVariantId.Value, nameof(defaultVariantId));
            }
            if (warrantyPolicyId.HasValue)
            {
                WarrantyPolicyId = DomainGuard.RequiredGuid(warrantyPolicyId.Value, nameof(warrantyPolicyId));
            }
            Name = name;
            Slug = slug;
            Model = model;
            ShortDescription = shortDescription;
            Description = description;
            Status = status;
            SeoTitle = seoTitle;
            SeoDescription = seoDescription;
            CreatedAt = createdAt;
            UpdatedAt = null;
            PublishedAt = status == ProductStatus.Published ? createdAt : null;
        }

        public Guid Id { get; private set; }
        public Guid BrandId { get; private set; }
        public Guid? DefaultVariantId { get; private set; }
        public Guid? WarrantyPolicyId { get; private set; }
        public string Name { get; private set; } = null!;
        public string Slug { get; private set; } = null!;
        public string? Model { get; private set; }
        public string? ShortDescription { get; private set; }
        public string? Description { get; private set; }
        public ProductStatus Status { get; private set; }
        public string? SeoTitle { get; private set; }
        public string? SeoDescription { get; private set; }
        public DateTime CreatedAt { get; private set; }
        public DateTime? UpdatedAt { get; private set; }
        public DateTime? PublishedAt { get; private set; }

        public void ChangeStatus(ProductStatus status, DateTime nowUtc)
        {
            if (!Enum.IsDefined(typeof(ProductStatus), status))
            {
                throw new ArgumentException($"The {nameof(status)} is not a valid value.", nameof(status));
            }

            if (nowUtc == default || nowUtc.Kind != DateTimeKind.Utc)
            {
                throw new ArgumentException("The current time must be a valid UTC value.", nameof(nowUtc));
            }

            if (Status == status)
            {
                return;
            }

            Status = status;
            UpdatedAt = nowUtc;
            if (Status == ProductStatus.Published)
            {
                PublishedAt = nowUtc;
            }
        }

        public void UpdateDetails(
            string name,
            string slug,
            string? model,
            string? shortDescription,
            string? description,
            string? seoTitle,
            string? seoDescription,
            DateTime nowUtc
        )
        {
            if (nowUtc == default || nowUtc.Kind != DateTimeKind.Utc)
            {
                throw new ArgumentException("The current time must be a valid UTC value.", nameof(nowUtc));
            }

            ValidateDetails(name, slug, model, seoTitle, seoDescription);

            bool unChanged =
                Name == name &&
                Slug == slug &&
                Model == model &&
                ShortDescription == shortDescription &&
                Description == description &&
                SeoTitle == seoTitle &&
                SeoDescription == seoDescription;

            if (unChanged)
            {
                return;
            }

            Name = name;
            Slug = slug;
            Model = model;
            ShortDescription = shortDescription;
            Description = description;
            SeoTitle = seoTitle;
            SeoDescription = seoDescription;
            UpdatedAt = nowUtc;
        }

        private static void ValidateDetails(
            string name,
            string slug,
            string? model,
            string? seoTitle,
            string? seoDescription
        )
        {
            DomainGuard.RequiredString(name, nameof(name));
            DomainGuard.RequiredString(slug, nameof(slug));
            DomainGuard.EnsureMaxLength(name, NameMaxLength, nameof(name));
            DomainGuard.EnsureMaxLength(slug, SlugMaxLength, nameof(slug));
            DomainGuard.EnsureMaxLength(model, ModelMaxLength, nameof(model));
            DomainGuard.EnsureMaxLength(seoTitle, SeoTitleMaxLength, nameof(seoTitle));
            DomainGuard.EnsureMaxLength(seoDescription, SeoDescriptionMaxLength, nameof(seoDescription));
        }
    }
}
