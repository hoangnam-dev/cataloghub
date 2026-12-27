using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CatalogHub.Api.Controllers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace CatalogHub.Api.IntegrationTests;

public sealed class ApiRequestTests
{
    [Theory]
    [InlineData("/api/brands")]
    [InlineData("/api/products")]
    public async Task Oversized_json_is_rejected_before_accessing_the_database(string route)
    {
        await using var factory = new WebApplicationFactory<BrandController>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("Seq:Enabled", "false");
            builder.UseSetting("ConnectionStrings:DefaultConnection", "Host=127.0.0.1;Port=1;Timeout=1");
        });
        factory.UseKestrel(0);
        using var client = factory.CreateClient();
        var input = new Dictionary<string, object>
        {
            ["name"] = "Test", ["slug"] = "test", ["description"] = new string('x', 65536)
        };
        if (route == "/api/products")
            input["brandId"] = Guid.NewGuid();
        using var response = await client.PostAsJsonAsync(route, input);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("BadHttpRequestException", body);
        Assert.DoesNotContain("Kestrel", body);
    }

    [Theory]
    [InlineData("/api/brands", 250)]
    [InlineData("/api/products", 350)]
    public async Task Swagger_describes_crud_operations_search_limits_and_conditional_writes(string route, int maxLength)
    {
        await using var factory = new WebApplicationFactory<BrandController>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("Seq:Enabled", "false");
            builder.UseSetting("ConnectionStrings:DefaultConnection", "Host=127.0.0.1;Port=1;Timeout=1");
        });
        using var client = factory.CreateClient();
        var api = await client.GetFromJsonAsync<JsonElement>("/swagger/v1/swagger.json");
        var paths = api.GetProperty("paths");
        var collection = paths.GetProperty(route);
        Assert.True(collection.GetProperty("post").GetProperty("responses").TryGetProperty("201", out _));
        var query = collection.GetProperty("get").GetProperty("parameters");
        Assert.Contains(query.EnumerateArray(), p =>
            string.Equals(p.GetProperty("name").GetString(), "search", StringComparison.OrdinalIgnoreCase)
            && p.GetProperty("in").GetString() == "query"
            && p.GetProperty("schema").GetProperty("maxLength").GetInt32() == maxLength);
        var item = paths.GetProperty(route + "/{id}");
        Assert.True(item.GetProperty("get").GetProperty("responses").TryGetProperty("200", out _));
        foreach (var method in new[] { "put", "delete" })
        {
            var operation = item.GetProperty(method);
            var parameters = operation.GetProperty("parameters");
            Assert.Single(parameters.EnumerateArray(), p => p.GetProperty("name").GetString() == "If-Match"
                && p.GetProperty("in").GetString() == "header");
            var responses = operation.GetProperty("responses");
            Assert.False(responses.GetProperty("204").TryGetProperty("content", out _));
            foreach (var code in new[] { "400", "404", "409", "412", "428" })
                Assert.True(responses.TryGetProperty(code, out _), code);
        }
    }
}
