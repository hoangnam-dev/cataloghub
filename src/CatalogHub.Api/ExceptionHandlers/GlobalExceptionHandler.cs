using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using CatalogHub.Application.Exceptions;

namespace CatalogHub.Api.ExceptionHandlers
{
    public class GlobalExceptionHandler(
        ILogger<GlobalExceptionHandler> logger,
        IProblemDetailsService problemDetailsService
    ) : IExceptionHandler
    {
        public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
        {
            var traceId = Activity.Current?.TraceId.ToString() ?? httpContext.TraceIdentifier;
            var (status, title, section) = exception switch
            {
                ResourceConflictException conflict => (StatusCodes.Status409Conflict, $"{conflict.Resource} conflict", "15.5.10"),
                BadHttpRequestException { StatusCode: StatusCodes.Status413PayloadTooLarge }
                    => (StatusCodes.Status413PayloadTooLarge, "Request body too large", "15.5.14"),
                _ => (StatusCodes.Status500InternalServerError, "Server Error", "15.6.1")
            };

            if (status == StatusCodes.Status500InternalServerError)
            {
                logger.LogError(exception, "Unhandled exception for {Method} {Path} with trace {TraceId}",
                    httpContext.Request.Method, httpContext.Request.Path.Value, traceId);
            }

            httpContext.Response.StatusCode = status;
            var problemDetails = new ProblemDetails
            {
                Status = status,
                Title = title,
                Type = $"https://www.rfc-editor.org/rfc/rfc9110#section-{section}",
                Detail = (exception as ResourceConflictException)?.Message,
                Instance = httpContext.Request.Path
            };
            problemDetails.Extensions["traceId"] = traceId;

            var written = await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
            {
                HttpContext = httpContext,
                ProblemDetails = problemDetails,
                Exception = exception
            });

            if (!written)
            {
                await httpContext.Response.WriteAsJsonAsync(
                    problemDetails,
                    options: null,
                    contentType: "application/problem+json",
                    cancellationToken: cancellationToken
                );
            }

            return true;
        }
    }
}
