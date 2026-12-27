using CatalogHub.Application.Exceptions;
using CatalogHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Npgsql;

namespace CatalogHub.Infrastructure.Data;

internal static class DatabaseExceptionMapper
{
    public static ResourceConflictException? Map(DbUpdateException error)
    {
        if (error.InnerException is not PostgresException { TableName: not null, ConstraintName: not null } postgres)
            return null;

        if (postgres.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            var entry = error.Entries.FirstOrDefault(e =>
                IsSlugIndex(e.Metadata, postgres.TableName, postgres.ConstraintName));
            if (entry is not null)
                return ResourceConflictException.DuplicateSlug(entry.Metadata.ClrType.Name, error);
        }

        if (postgres is 
            { 
                SqlState: PostgresErrorCodes.ForeignKeyViolation,
                ConstraintName: BrandConfiguration.ProductForeignKey
            }
        )
        {
            if(error.Entries.Any(e => 
                e.Entity is Brand &&
                e.State == EntityState.Deleted
            ))
            {
                return ResourceConflictException.InUse(
                    nameof(Brand),
                    nameof(Product),
                    error
                );
            }

            if(error.Entries.Any(e =>
                e.Entity is Product &&
                e.State is EntityState.Added or EntityState.Modified
            ))
            {
                return ResourceConflictException.MissingReference(
                    nameof(Product),
                    nameof(Brand),
                    error
                );
            }
        }

        return null;
    }

    private static bool IsSlugIndex(IEntityType entity, string table, string indexName) =>
        entity.GetTableName() == table && entity.GetIndexes().Any(index =>
            index.IsUnique && index.Properties is [{ Name: "Slug" }] && index.GetDatabaseName() == indexName);
}
