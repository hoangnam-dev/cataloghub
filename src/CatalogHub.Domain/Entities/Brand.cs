using CatalogHub.Domain.Interfaces;

namespace CatalogHub.Domain.Entities;

public sealed class Brand : IVersionedEntity
{
    public const int NameMaxLength = 200;
    public const int SlugMaxLength = 250;

    private Brand() { }

    public Brand(Guid id, string name, string slug, string? description, DateTime createdAt)
    {
        Id = DomainGuard.RequiredGuid(id);
        CreatedAt = DomainGuard.RequiredUtc(createdAt);
        (Name, Slug, Description) = ValidateDetails(name, slug, description);
    }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = null!;
    public string Slug { get; private set; } = null!;
    public string? Description { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public long Version { get; private set; } = 1;

    public void UpdateDetails(string name, string slug, string? description, DateTime nowUtc)
    {
        var details = ValidateDetails(name, slug, description);
        DomainGuard.RequiredUtc(nowUtc);
        if ((Name, Slug, Description) == details)
            return;

        (Name, Slug, Description) = details;
        UpdatedAt = nowUtc;
    }

    private static (string, string, string?) ValidateDetails(string name, string slug, string? description)
    {
        DomainGuard.RequiredString(name);
        DomainGuard.RequiredString(slug);

        DomainGuard.EnsureMaxLength(name, NameMaxLength);
        DomainGuard.EnsureMaxLength(slug, SlugMaxLength);

        DomainGuard.EnsureNoNullCharacters(description);

        return (name.Trim(), slug.Trim(), description);
    }
}
