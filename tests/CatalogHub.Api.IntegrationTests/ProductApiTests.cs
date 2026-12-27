using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;
using static CatalogHub.Api.IntegrationTests.ApiAssertions;

namespace CatalogHub.Api.IntegrationTests;

public sealed class ProductApiTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    private const string Route = "/api/products";
    private HttpClient Client => fixture.Client;

    [Fact]
    public async Task Crud_round_trip_preserves_server_fields_and_no_op_does_not_change_the_etag()
    {
        var brandId = await fixture.CreateBrandAsync("crud");
        var (uri, tag, product) = await CreateAsync(new { brandId, name = "Laptop", slug = "laptop" });
        Assert.Equal("Draft", product.GetProperty("status").GetString());
        Assert.Equal(brandId, product.GetProperty("brandId").GetGuid());
        var createdAt = product.GetProperty("createdAt").GetDateTime();
        Assert.Equal(DateTimeKind.Utc, createdAt.Kind);
        Assert.Equal(JsonValueKind.Null, product.GetProperty("updatedAt").ValueKind);
        Assert.Equal(JsonValueKind.Null, product.GetProperty("publishedAt").ValueKind);
        await AssertUnchangedAsync(uri, tag, product);

        var edit = new
        {
            brandId = await fixture.CreateBrandAsync("new-brand"),
            name = "Laptop Pro", slug = "laptop-pro", model = "LP-2", status = "Published",
            shortDescription = "Portable", description = "Lightweight laptop",
            seoTitle = "Laptop Pro", seoDescription = "Laptop specifications"
        };
        using var update = await fixture.WriteAsync(HttpMethod.Put, uri, tag, edit);
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);
        Assert.Empty(await update.Content.ReadAsByteArrayAsync());

        using var read = await Client.GetAsync(uri);
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        var current = await read.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(product.GetProperty("id").GetGuid(), current.GetProperty("id").GetGuid());
        foreach (var field in JsonSerializer.SerializeToElement(edit).EnumerateObject())
            Assert.True(JsonElement.DeepEquals(field.Value, current.GetProperty(field.Name)), field.Name);
        Assert.Equal(createdAt, current.GetProperty("createdAt").GetDateTime());
        var updatedAt = current.GetProperty("updatedAt").GetDateTime();
        Assert.Equal(DateTimeKind.Utc, updatedAt.Kind);
        Assert.Equal(updatedAt, current.GetProperty("publishedAt").GetDateTime());
        var newTag = read.Headers.ETag!.ToString();
        Assert.Equal("\"2\"", newTag);
        Assert.False(current.TryGetProperty("version", out _));

        using var unchanged = await fixture.WriteAsync(HttpMethod.Put, uri, newTag, edit);
        Assert.Equal(HttpStatusCode.NoContent, unchanged.StatusCode);
        await AssertUnchangedAsync(uri, newTag, current);

        using var deleted = await fixture.WriteAsync(HttpMethod.Delete, uri, newTag);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Empty(await deleted.Content.ReadAsByteArrayAsync());
        await AssertProblemAsync(await Client.GetAsync(uri), HttpStatusCode.NotFound);
        await AssertProblemAsync(await fixture.WriteAsync(HttpMethod.Put, uri, newTag, edit), HttpStatusCode.NotFound);
        await AssertProblemAsync(await fixture.WriteAsync(HttpMethod.Delete, uri, newTag), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Published_product_has_identical_microsecond_timestamps_on_create_and_read()
    {
        var brandId = await fixture.CreateBrandAsync("published");
        var time = DateTimeOffset.UnixEpoch.AddTicks(1_234_567);
        using var client = fixture.CreateClientWithClock(new FixedClock(time));
        using var response = await client.PostAsJsonAsync(Route,
            new { brandId, name = "Monitor", slug = "published", status = "Published" });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var product = await response.Content.ReadFromJsonAsync<JsonElement>();
        var expected = DateTime.UnixEpoch.AddTicks(1_234_560);
        Assert.Equal(expected, product.GetProperty("createdAt").GetDateTime());
        Assert.Equal(expected, product.GetProperty("publishedAt").GetDateTime());
        Assert.Equal(JsonValueKind.Null, product.GetProperty("updatedAt").ValueKind);
        await AssertUnchangedAsync(response.Headers.Location!, response.Headers.ETag!.ToString(), product);
    }

    [Fact]
    public async Task Missing_brand_rejects_create_and_update_without_changing_the_product()
    {
        var missing = new { brandId = Guid.NewGuid(), name = "Unknown", slug = "unknown", status = "Draft" };
        const string detail = "The referenced brand does not exist";
        await AssertProblemAsync(await Client.PostAsJsonAsync(Route, missing),
            HttpStatusCode.Conflict, detail, "Product conflict");

        var brandId = await fixture.CreateBrandAsync("known");
        var (uri, tag, original) = await CreateAsync(new { brandId, name = "Known", slug = "known" });
        await AssertProblemAsync(await fixture.WriteAsync(HttpMethod.Put, uri, tag, missing),
            HttpStatusCode.Conflict, detail, "Product conflict");
        await AssertUnchangedAsync(uri, tag, original);
    }

    [Fact]
    public async Task Only_one_concurrent_writer_can_use_the_same_etag()
    {
        var brandId = await fixture.CreateBrandAsync("race");
        var (uri, tag, _) = await CreateAsync(new { brandId, name = "Original", slug = "race" });
        var edits = new[] { "First", "Second" }.Select(name =>
            fixture.WriteAsync(HttpMethod.Put, uri, tag, new { brandId, name, slug = "race", status = "Draft" }));
        var results = await Task.WhenAll(edits);
        using var winner = Assert.Single(results, r => r.StatusCode == HttpStatusCode.NoContent);
        await AssertProblemAsync(Assert.Single(results, r => r.StatusCode == HttpStatusCode.PreconditionFailed),
            HttpStatusCode.PreconditionFailed);

        await AssertProblemAsync(await fixture.WriteAsync(HttpMethod.Delete, uri, tag), HttpStatusCode.PreconditionFailed);
        using var read = await Client.GetAsync(uri);
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        Assert.Equal("\"2\"", read.Headers.ETag?.ToString());
        var product = await read.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(results[0] == winner ? "First" : "Second", product.GetProperty("name").GetString());
    }

    [Fact]
    public async Task Put_and_delete_require_a_single_strong_current_etag()
    {
        var brandId = await fixture.CreateBrandAsync("preconditions");
        var (uri, tag, original) = await CreateAsync(new { brandId, name = "Original", slug = "preconditions" });
        var edit = new { brandId, name = "Edited", slug = "edited", status = "Draft" };
        await AssertProblemAsync(await Client.PutAsJsonAsync(uri, edit), HttpStatusCode.PreconditionRequired);
        await AssertProblemAsync(await Client.DeleteAsync(uri), HttpStatusCode.PreconditionRequired);

        foreach (var invalid in new[] { "1", "W/\"1\"", "*", "\"01\"", "\"1\", \"2\"", "\"9223372036854775808\"" })
        {
            await AssertProblemAsync(await fixture.WriteAsync(HttpMethod.Put, uri, invalid, edit), HttpStatusCode.BadRequest);
            await AssertProblemAsync(await fixture.WriteAsync(HttpMethod.Delete, uri, invalid), HttpStatusCode.BadRequest);
        }

        await AssertProblemAsync(await fixture.WriteAsync(HttpMethod.Put, uri, "\"4294967296\"", edit),
            HttpStatusCode.PreconditionFailed);
        await AssertUnchangedAsync(uri, tag, original);
    }

    [Theory]
    [InlineData("brandId")]
    [InlineData("name")]
    [InlineData("slug")]
    public async Task Required_fields_cannot_be_omitted_on_create_or_update(string field)
    {
        var input = new Dictionary<string, object>
        {
            ["brandId"] = Guid.NewGuid(), ["name"] = "Laptop", ["slug"] = "required", ["status"] = "Draft"
        };
        input.Remove(field);
        await AssertInvalidWriteAsync(input);
    }

    [Theory]
    [InlineData("brandId", "00000000-0000-0000-0000-000000000000")]
    [InlineData("brandId", "invalid")]
    [InlineData("defaultVariantId", "00000000-0000-0000-0000-000000000000")]
    [InlineData("warrantyPolicyId", "00000000-0000-0000-0000-000000000000")]
    [InlineData("name", null)]
    [InlineData("name", " ")]
    [InlineData("slug", "\t")]
    [InlineData("name", "bad\0name")]
    [InlineData("slug", "bad\0slug")]
    [InlineData("model", "bad\0model")]
    [InlineData("description", "bad\0text")]
    [InlineData("shortDescription", "bad\0text")]
    [InlineData("seoTitle", "bad\0title")]
    [InlineData("seoDescription", "bad\0text")]
    [InlineData("status", 99)]
    [InlineData("status", "Unknown")]
    [InlineData("id", "71894c7a-b831-498f-80fc-c8a6359f4c96")]
    [InlineData("version", 7)]
    [InlineData("createdAt", "2026-01-01T00:00:00Z")]
    public async Task Invalid_fields_are_rejected_on_create_and_update(string field, object? value)
    {
        var input = new Dictionary<string, object?>
        {
            ["brandId"] = Guid.NewGuid(), ["name"] = "Laptop", ["slug"] = "invalid", ["status"] = "Draft"
        };
        input[field] = value;
        await AssertInvalidWriteAsync(input);
    }

    [Theory]
    [InlineData("name", 300)]
    [InlineData("slug", 350)]
    [InlineData("model", 150)]
    [InlineData("seoTitle", 250)]
    [InlineData("seoDescription", 500)]
    public async Task Text_limits_accept_the_boundary_and_reject_one_extra_character(string field, int limit)
    {
        var slug = $"limit-{field}";
        var input = new Dictionary<string, object?>
        {
            ["brandId"] = await fixture.CreateBrandAsync(slug), ["name"] = "Laptop",
            ["slug"] = slug, ["status"] = "Draft", ["defaultVariantId"] = null, ["warrantyPolicyId"] = null
        };
        var text = new string('x', limit);
        input[field] = text;
        var (_, _, product) = await CreateAsync(input);
        Assert.Equal(text, product.GetProperty(field).GetString());
        input[field] = text + "x";
        await AssertInvalidWriteAsync(input);
    }

    [Fact]
    public async Task Omitting_status_defaults_to_draft_on_create_but_is_invalid_on_update()
    {
        var brandId = await fixture.CreateBrandAsync("required-status");
        var input = new { brandId, name = "Monitor", slug = "required-status" };
        var (uri, tag, product) = await CreateAsync(input);
        Assert.Equal("Draft", product.GetProperty("status").GetString());
        await AssertProblemAsync(await fixture.WriteAsync(HttpMethod.Put, uri, tag, input), HttpStatusCode.BadRequest);
        await AssertUnchangedAsync(uri, tag, product);
    }

    [Fact]
    public async Task Search_filters_by_name_or_slug_before_counting_and_paging()
    {
        var brandId = await fixture.CreateBrandAsync("search");
        await CreateAsync(new { brandId, name = "Monitor", slug = "filter-d", description = "Orchid" });
        await CreateAsync(new { brandId, name = "Orchid", slug = "filter-c-orchid" });
        await CreateAsync(new { brandId, name = "Wild ORCHID", slug = "filter-a" });
        await CreateAsync(new { brandId, name = "Laptop", slug = "filter-b-orchid" });

        var query = $"{Route}?search=%20oRcHiD%20&pageSize=2";
        var page = await Client.GetFromJsonAsync<JsonElement>(query);
        AssertPagination(page, page: 1, pageSize: 2, totalCount: 3, totalPages: 2);
        Assert.Equal(["filter-a", "filter-b-orchid"], Slugs(page));
        foreach (var item in page.GetProperty("items").EnumerateArray())
            Assert.Equal(["id", "name", "slug"], item.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal));

        var last = await Client.GetFromJsonAsync<JsonElement>($"{query}&page=2");
        AssertPagination(last, page: 2, pageSize: 2, totalCount: 3, totalPages: 2);
        Assert.Equal(["filter-c-orchid"], Slugs(last));
        var beyond = await Client.GetFromJsonAsync<JsonElement>($"{query}&page=3");
        AssertPagination(beyond, page: 3, pageSize: 2, totalCount: 3, totalPages: 2);
        Assert.Empty(Slugs(beyond));
        var empty = await Client.GetFromJsonAsync<JsonElement>($"{Route}?search=no-such-product");
        AssertPagination(empty, page: 1, pageSize: 20, totalCount: 0, totalPages: 0);
        Assert.Empty(Slugs(empty));
    }

    [Fact]
    public async Task Search_treats_wildcards_as_text_and_allows_the_longest_slug_after_trimming()
    {
        var brandId = await fixture.CreateBrandAsync("literal");
        var slug = new string('z', 350);
        await CreateAsync(new { brandId, name = "Màn hình 10%_OFF", slug });
        await CreateAsync(new { brandId, name = "Màn hình 100XOFF", slug = "other" });
        var term = Uri.EscapeDataString("MÀN HÌNH 10%_off");
        Assert.Equal([slug], Slugs(await Client.GetFromJsonAsync<JsonElement>($"{Route}?search={term}")));
        Assert.Equal([slug], Slugs(await Client.GetFromJsonAsync<JsonElement>($"{Route}?search=%20{slug}%20")));
        await AssertProblemAsync(await Client.GetAsync($"{Route}?search={slug}z"), HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("page=2147483647")]
    [InlineData("pageSize=0")]
    [InlineData("pageSize=101")]
    [InlineData("search=bad%00term")]
    public async Task Invalid_list_parameters_return_validation_errors(string query)
    {
        await AssertProblemAsync(await Client.GetAsync($"{Route}?{query}"), HttpStatusCode.BadRequest);
    }

    private async Task AssertInvalidWriteAsync(object input)
    {
        await AssertProblemAsync(await Client.PostAsJsonAsync(Route, input), HttpStatusCode.BadRequest);
        var uri = new Uri($"{Route}/{Guid.NewGuid()}", UriKind.Relative);
        await AssertProblemAsync(await fixture.WriteAsync(HttpMethod.Put, uri, "\"1\"", input), HttpStatusCode.BadRequest);
    }

    private async Task<(Uri Uri, string Tag, JsonElement Body)> CreateAsync(object input)
    {
        using var created = await Client.PostAsJsonAsync(Route, input);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var body = await created.Content.ReadFromJsonAsync<JsonElement>();
        var id = body.GetProperty("id").GetGuid();
        Assert.NotEqual(Guid.Empty, id);
        Assert.False(body.TryGetProperty("version", out _));
        var uri = created.Headers.Location!;
        Assert.Equal($"{Route}/{id}", uri.AbsolutePath);
        var tag = created.Headers.ETag!.ToString();
        Assert.Equal("\"1\"", tag);
        return (uri, tag, body);
    }

    private async Task AssertUnchangedAsync(Uri uri, string tag, JsonElement expected)
    {
        using var read = await Client.GetAsync(uri);
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        Assert.Equal(tag, read.Headers.ETag?.ToString());
        Assert.True(JsonElement.DeepEquals(expected, await read.Content.ReadFromJsonAsync<JsonElement>()));
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
