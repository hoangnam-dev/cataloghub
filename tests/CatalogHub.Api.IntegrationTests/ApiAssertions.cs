using System.Net;
using System.Text.Json;
using Xunit;

namespace CatalogHub.Api.IntegrationTests;

internal static class ApiAssertions
{
    public static void AssertPagination(JsonElement result, int page, int pageSize, long totalCount, long totalPages)
    {
        Assert.Equal(["items", "page", "pageSize", "totalCount", "totalPages"],
            result.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal));
        Assert.Equal(page, result.GetProperty("page").GetInt32());
        Assert.Equal(pageSize, result.GetProperty("pageSize").GetInt32());
        Assert.Equal(totalCount, result.GetProperty("totalCount").GetInt64());
        Assert.Equal(totalPages, result.GetProperty("totalPages").GetInt64());
    }

    public static string[] Slugs(JsonElement page) =>
        page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("slug").GetString()!).ToArray();

    public static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status, string? detail = null, string? title = null)
    {
        using (response)
        {
            Assert.Equal(status, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            var body = await response.Content.ReadAsStringAsync();
            using var document = JsonDocument.Parse(body);
            Assert.Equal((int)status, document.RootElement.GetProperty("status").GetInt32());
            if (title is not null)
                Assert.Equal(title, document.RootElement.GetProperty("title").GetString());
            if (detail is not null)
                Assert.Equal(detail, document.RootElement.GetProperty("detail").GetString());
            Assert.Matches("^[0-9a-f]{32}$", document.RootElement.GetProperty("traceId").GetString()!);
            Assert.DoesNotContain("PostgresException", body);
            Assert.DoesNotContain("IX_Brands", body);
            Assert.DoesNotContain("IX_Products", body);
            Assert.DoesNotContain("FK_Products", body);
        }
    }
}
