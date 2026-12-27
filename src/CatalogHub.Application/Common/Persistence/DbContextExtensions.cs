using CatalogHub.Application.Common.Results;
using CatalogHub.Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CatalogHub.Application.Common.Persistence;

internal static class DbContextExtensions
{
    public static async Task<ChangeResult> SaveWithConcurrencyAsync(this IApplicationDbContext context, CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return ChangeResult.Success;
        }
        catch(DbUpdateConcurrencyException)
        {
            return ChangeResult.VersionMismatch;
        }
    }
}