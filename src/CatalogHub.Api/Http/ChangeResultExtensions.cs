using CatalogHub.Application.Common.Results;
using Microsoft.AspNetCore.Mvc;

namespace CatalogHub.Api.Http;

internal static class ChangeResultExtensions
{
    public static IActionResult ToActionResult(this ControllerBase controllerBase, ChangeResult result)
    {
        return result switch
        {
            ChangeResult.Success => controllerBase.NoContent(),
            ChangeResult.NotFound => controllerBase.NotFound(),
            ChangeResult.VersionMismatch  => controllerBase.Problem(
                statusCode: StatusCodes.Status412PreconditionFailed,
                title: "The resource has changed. Fetch its current ETag and retry"
            ),
            _ => throw new ArgumentOutOfRangeException(nameof(result))
        };
    }
}