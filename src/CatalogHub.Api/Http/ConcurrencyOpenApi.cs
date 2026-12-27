using System.Globalization;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace CatalogHub.Api.Http;

[AttributeUsage(AttributeTargets.Method)]
internal sealed class ProducesETagAttribute(int statusCode) : Attribute
{
    public string Code { get; } = statusCode.ToString(CultureInfo.InvariantCulture);
}

internal sealed class ConcurrencyOpenApi : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        Describe(operation, context.ApiDescription);
    }

    public static void Describe(OpenApiOperation operation, ApiDescription api)
    {
        var header = operation.Parameters?
            .OfType<OpenApiParameter>()
            .SingleOrDefault(p =>
                p.In == ParameterLocation.Header &&
                string.Equals(p.Name, EntityTag.IfMatchHeader, StringComparison.OrdinalIgnoreCase)
            );
        
        if(header is not null && operation.Responses?.ContainsKey("428") == true)
        {
            header.Required = true;
            header.Description = "Send the current strong ETag including double quotes";
            header.Schema = new OpenApiSchema
            {
                Type = JsonSchemaType.String
            };
            header.Example = JsonValue.Create(EntityTag.Format(1));
        }

        var marker = api.ActionDescriptor.EndpointMetadata
            .OfType<ProducesETagAttribute>()
            .SingleOrDefault();

        if(marker is null ||
            operation.Responses?.TryGetValue(marker.Code, out var result) != true ||
            result is not OpenApiResponse response
        )
        {
            return;
        }

        response.Headers ??= new Dictionary<string, IOpenApiHeader>(StringComparer.OrdinalIgnoreCase);

        response.Headers["ETag"] = new OpenApiHeader
        {
            Required = true,
            Description = "Strong entity tag for the next conditional write",
            Schema = new OpenApiSchema
            {
                Type = JsonSchemaType.String
            },
            Example =JsonValue.Create(EntityTag.Format(1))
        };
    }
}