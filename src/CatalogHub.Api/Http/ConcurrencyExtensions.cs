using Microsoft.AspNetCore.Mvc;

namespace CatalogHub.Api.Http;
internal static class ConcurrencyExtensions
{
    public static IActionResult? ValidateIfMatch(this ControllerBase controllerBase, string? ifMatch, out long version)
    {
        version = 0;

        if(ifMatch is null)
        {
            return controllerBase.Problem(
                statusCode: StatusCodes.Status428PreconditionRequired,
                title: "If-Match is required"
            );
        }

        if (!EntityTag.TryParse(ifMatch, out version))
        {
            controllerBase.ModelState.AddModelError(
                EntityTag.IfMatchHeader,
                "Supply one strong ETag returned by the endpoint"
            );

            return controllerBase.ValidationProblem(controllerBase.ModelState);
        }

        return null;
    }
}