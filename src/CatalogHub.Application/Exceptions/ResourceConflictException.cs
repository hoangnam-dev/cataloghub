namespace CatalogHub.Application.Exceptions;

public sealed class ResourceConflictException : Exception
{
    private ResourceConflictException(string resource, string message, Exception cause) : base(message, cause)
    {
        Resource = resource;
    }

    public string Resource { get; }

    public static ResourceConflictException DuplicateSlug(string resource, Exception cause) =>
        new(resource, $"The {resource.ToLowerInvariant()} slug is already in use.", cause);

    public static ResourceConflictException InUse(string resource, string dependent, Exception cause) =>
        new(resource, $"The {resource.ToLowerInvariant()} is referenced by a {dependent.ToLowerInvariant()}.", cause);

    public static ResourceConflictException MissingReference(string resource, string reference, Exception cause) =>
        new(resource, $"The referenced {reference.ToLowerInvariant()} does not exist", cause);
}
