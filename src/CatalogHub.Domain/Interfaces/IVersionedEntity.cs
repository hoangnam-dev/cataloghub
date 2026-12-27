namespace CatalogHub.Domain.Interfaces;

public interface IVersionedEntity
{
    long Version { get; }
}