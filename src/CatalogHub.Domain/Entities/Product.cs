using CatalogHub.Domain.Enums;
using CatalogHub.Domain.Interfaces;

namespace CatalogHub.Domain.Entities
{
    public class Product : IVersionedEntity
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
            ValidateDetails(name, slug, model, shortDescription, description, seoTitle, seoDescription);
            DomainGuard.RequiredUtc(createdAt);
            if (!Enum.IsDefined(typeof(ProductStatus), status))
            {
                throw new ArgumentException($"The {nameof(status)} is not a valid value", nameof(status));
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
        public long Version { get; private set; } = 1;

        public void ChangeStatus(ProductStatus status, DateTime nowUtc)
        {
            if (!Enum.IsDefined(typeof(ProductStatus), status))
            {
                throw new ArgumentException($"The {nameof(status)} is not a valid value", nameof(status));
            }
            DomainGuard.RequiredUtc(nowUtc);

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
            DomainGuard.RequiredUtc(nowUtc);

            ValidateDetails(name, slug, model, shortDescription, description, seoTitle, seoDescription);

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

        public void UpdateBrand(Guid brandId, DateTime nowUtc)
        {
            DomainGuard.RequiredGuid(brandId, nameof(brandId));
            DomainGuard.RequiredUtc(nowUtc);

            if (BrandId == brandId)
            {
                return;
            }

            BrandId = brandId;
            UpdatedAt = nowUtc;
        }

        public void UpdateDefaultVariant(Guid? defaultVariantId, DateTime nowUtc)
        {
            if (defaultVariantId.HasValue)
            {
                DomainGuard.RequiredGuid(defaultVariantId.Value, nameof(defaultVariantId));
            }
            DomainGuard.RequiredUtc(nowUtc);

            if (DefaultVariantId == defaultVariantId)
            {
                return;
            }

            DefaultVariantId = defaultVariantId;
            UpdatedAt = nowUtc;
        }

        public void UpdateWarrantyPolicy(Guid? warrantyPolicyId, DateTime nowUtc)
        {
            if (warrantyPolicyId.HasValue)
            {
                DomainGuard.RequiredGuid(warrantyPolicyId.Value, nameof(warrantyPolicyId));
            }
            DomainGuard.RequiredUtc(nowUtc);

            if (WarrantyPolicyId == warrantyPolicyId)
            {
                return;
            }

            WarrantyPolicyId = warrantyPolicyId;
            UpdatedAt = nowUtc;
        }

        private static void ValidateDetails(
            string name,
            string slug,
            string? model,
            string? shortDescription,
            string? description,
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

            DomainGuard.EnsureNoNullCharacters(model);
            DomainGuard.EnsureNoNullCharacters(shortDescription);
            DomainGuard.EnsureNoNullCharacters(description);
            DomainGuard.EnsureNoNullCharacters(seoTitle);
            DomainGuard.EnsureNoNullCharacters(seoDescription);
        }
    }
}
