using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CatalogHub.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using Xunit;
using static CatalogHub.Api.IntegrationTests.ApiAssertions;

namespace CatalogHub.Api.IntegrationTests;

public sealed class BrandApiTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    private const string Route = "/api/brands";
    private HttpClient Client => fixture.Client;

    [Fact]
    public async Task Upgrade_script_preserves_existing_products_after_brand_backfill()
    {
        var connectionString = new NpgsqlConnectionStringBuilder(fixture.ConnectionString) { SearchPath = "upgrade" };
        var options = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(connectionString.ConnectionString).Options;
        await using var db = new AppDbContext(options);
        await db.Database.ExecuteSqlRawAsync("CREATE SCHEMA upgrade");
        var migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync("AddProductTable");
        var brandId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO "Products" ("Id", "BrandId", "Name", "Slug", "CreatedAt")
            VALUES ({productId}, {brandId}, 'Old laptop', 'legacy', now())
            """);
        await migrator.MigrateAsync("AddBrands");

        var failure = await Assert.ThrowsAsync<PostgresException>(() => migrator.MigrateAsync("LinkProductsToBrands"));
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, failure.SqlState);
        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO "Brands" ("Id", "Name", "Slug", "CreatedAt")
            VALUES ({brandId}, 'Legacy', 'legacy', now())
            """);

        var script = migrator.GenerateScript("AddBrands", "LinkProductsToBrands");
        await db.Database.ExecuteSqlRawAsync(script);
        Assert.Equal(brandId, await db.Products.Where(p => p.Id == productId).Select(p => p.BrandId).SingleAsync());
        Assert.Contains(await db.Database.GetAppliedMigrationsAsync(), m => m.EndsWith("_LinkProductsToBrands", StringComparison.Ordinal));
        await migrator.MigrateAsync("AddProductTable");
        Assert.True(await db.Products.AnyAsync(p => p.Id == productId && p.BrandId == brandId));
    }

    [Fact]
    public async Task Crud_round_trip_preserves_server_fields_and_detects_no_op()
    {
        var input = new { name = "  Acer  ", slug = "  acer  ", description = "Máy tính" };
        using var created = await Client.PostAsJsonAsync(Route, input);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var brand = await created.Content.ReadFromJsonAsync<JsonElement>();
        var id = brand.GetProperty("id").GetGuid();
        Assert.NotEqual(Guid.Empty, id);
        var uri = created.Headers.Location!;
        Assert.Equal($"{Route}/{id}", uri.AbsolutePath);
        Assert.Equal("Acer", brand.GetProperty("name").GetString());
        Assert.Equal("acer", brand.GetProperty("slug").GetString());
        Assert.Equal("Máy tính", brand.GetProperty("description").GetString());
        Assert.Equal(DateTimeKind.Utc, brand.GetProperty("createdAt").GetDateTime().Kind);
        Assert.Equal(JsonValueKind.Null, brand.GetProperty("updatedAt").ValueKind);
        var tag = created.Headers.ETag!.Tag;
        Assert.Equal("\"1\"", tag);
        Assert.False(brand.TryGetProperty("version", out _));

        using var unchanged = await fixture.WriteAsync(HttpMethod.Put, uri, tag, input);
        Assert.Equal(HttpStatusCode.NoContent, unchanged.StatusCode);
        using var firstRead = await Client.GetAsync(uri);
        Assert.Equal(tag, firstRead.Headers.ETag!.Tag);
        Assert.True(JsonElement.DeepEquals(brand, await firstRead.Content.ReadFromJsonAsync<JsonElement>()));

        using var updated = await fixture.WriteAsync(HttpMethod.Put, uri, tag, new { name = "Acer Inc.", slug = "acer-inc" });
        Assert.Equal(HttpStatusCode.NoContent, updated.StatusCode);
        using var read = await Client.GetAsync(uri);
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        var current = await read.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(id, current.GetProperty("id").GetGuid());
        Assert.Equal("Acer Inc.", current.GetProperty("name").GetString());
        Assert.Equal("acer-inc", current.GetProperty("slug").GetString());
        Assert.Equal(JsonValueKind.Null, current.GetProperty("description").ValueKind);
        Assert.Equal(brand.GetProperty("createdAt").GetDateTime(), current.GetProperty("createdAt").GetDateTime());
        Assert.Equal(DateTimeKind.Utc, current.GetProperty("updatedAt").GetDateTime().Kind);
        Assert.Equal("\"2\"", read.Headers.ETag!.Tag);

        using var deleted = await fixture.WriteAsync(HttpMethod.Delete, uri, read.Headers.ETag.Tag);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.GetAsync(uri)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await fixture.WriteAsync(HttpMethod.Delete, uri, tag)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await fixture.WriteAsync(HttpMethod.Put, uri, tag, input)).StatusCode);
    }

    [Theory]
    [InlineData(" ", "valid", null)]
    [InlineData("Valid", "\t", null)]
    [InlineData(null, "valid", null)]
    [InlineData("Valid", null, null)]
    [InlineData("Valid", "bad\0slug", null)]
    [InlineData("Valid", "valid", "bad\0text")]
    public async Task Invalid_input_is_rejected_on_create_and_update(string? name, string? slug, string? description)
    {
        var input = new { name, slug, description };
        await AssertProblemAsync(await Client.PostAsJsonAsync(Route, input), HttpStatusCode.BadRequest);
        await AssertProblemAsync(await fixture.WriteAsync(HttpMethod.Put, new Uri($"{Route}/{Guid.NewGuid()}", UriKind.Relative),
            "\"1\"", input), HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Length_limits_and_unknown_fields_are_enforced()
    {
        var name = new string('n', 200);
        var slug = new string('s', 250);
        await AssertProblemAsync(await Client.PostAsJsonAsync(Route, new { name = name + "n", slug }), HttpStatusCode.BadRequest);
        await AssertProblemAsync(await Client.PostAsJsonAsync(Route, new { name, slug = slug + "s" }), HttpStatusCode.BadRequest);
        await AssertProblemAsync(await Client.PostAsJsonAsync(Route, new { name, slug, id = Guid.NewGuid() }), HttpStatusCode.BadRequest);
        using var created = await Client.PostAsJsonAsync(Route, new { name, slug });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
    }

    [Fact]
    public async Task Duplicate_slug_race_allows_one_writer_and_rejected_rename_preserves_data()
    {
        var input = new { name = "Shared", slug = "shared" };
        var responses = await Task.WhenAll(Client.PostAsJsonAsync(Route, input), Client.PostAsJsonAsync(Route, input));
        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
        await AssertProblemAsync(Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Conflict),
            HttpStatusCode.Conflict, "The brand slug is already in use.", "Brand conflict");

        var (uri, tag) = await CreateAsync("original");
        await AssertProblemAsync(await fixture.WriteAsync(HttpMethod.Put, uri, tag, input), HttpStatusCode.Conflict);
        var brand = await Client.GetFromJsonAsync<JsonElement>(uri);
        Assert.Equal("original", brand.GetProperty("slug").GetString());
    }

    [Fact]
    public async Task Conditional_writes_reject_missing_malformed_and_stale_versions()
    {
        var (uri, tag) = await CreateAsync("version");
        var input = new { name = "Next", slug = "version-2" };
        await AssertProblemAsync(await Client.PutAsJsonAsync(uri, input), HttpStatusCode.PreconditionRequired);
        await AssertProblemAsync(await Client.DeleteAsync(uri), HttpStatusCode.PreconditionRequired);
        await AssertProblemAsync(await fixture.WriteAsync(HttpMethod.Put, uri, "bad", input), HttpStatusCode.BadRequest);
        var results = await Task.WhenAll(
            fixture.WriteAsync(HttpMethod.Put, uri, tag, input),
            fixture.WriteAsync(HttpMethod.Put, uri, tag, new { name = "Other", slug = "version-3" }));
        Assert.Single(results, r => r.StatusCode == HttpStatusCode.NoContent);
        await AssertProblemAsync(Assert.Single(results, r => r.StatusCode == HttpStatusCode.PreconditionFailed),
            HttpStatusCode.PreconditionFailed);
        await AssertProblemAsync(await fixture.WriteAsync(HttpMethod.Delete, uri, tag), HttpStatusCode.PreconditionFailed);
        Assert.Equal(HttpStatusCode.OK, (await Client.GetAsync(uri)).StatusCode);
    }

    [Fact]
    public async Task Brand_accepts_64_bit_etags_and_rejects_old_and_overflowing_tags()
    {
        var (uri, originalTag) = await CreateAsync("large-version");
        var id = Guid.Parse(uri.Segments[^1]);
        var options = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(fixture.ConnectionString).Options;
        await using var db = new AppDbContext(options);
        await db.Database.ExecuteSqlAsync($"""UPDATE "Brands" SET "Version" = 4294967296 WHERE "Id" = {id}""");

        using var read = await Client.GetAsync(uri);
        Assert.Equal("\"4294967296\"", read.Headers.ETag!.Tag);
        await AssertProblemAsync(await fixture.WriteAsync(HttpMethod.Delete, uri, originalTag), HttpStatusCode.PreconditionFailed);
        await AssertProblemAsync(await fixture.WriteAsync(HttpMethod.Delete, uri, "\"9223372036854775808\""), HttpStatusCode.BadRequest);
        using var update = await fixture.WriteAsync(HttpMethod.Put, uri, read.Headers.ETag.Tag,
            new { name = "Renamed", slug = "large-version" });
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);
        using var current = await Client.GetAsync(uri);
        Assert.Equal("\"4294967297\"", current.Headers.ETag!.Tag);
        using var delete = await fixture.WriteAsync(HttpMethod.Delete, uri, current.Headers.ETag.Tag);
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
    }

    [Fact]
    public async Task Database_rejects_a_delete_if_another_writer_commits_after_the_read()
    {
        var (uri, tag) = await CreateAsync("read-before-write");
        var id = Guid.Parse(uri.Segments[^1]);
        var options = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(fixture.ConnectionString).Options;
        await using var otherContext = new AppDbContext(options);
        var stale = await otherContext.Brands.SingleAsync(b => b.Id == id);
        using var response = await fixture.WriteAsync(HttpMethod.Put, uri, tag, new { name = "New", slug = "new-slug" });
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        otherContext.Brands.Remove(stale);
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => otherContext.SaveChangesAsync());
        var current = await Client.GetFromJsonAsync<JsonElement>(uri);
        Assert.Equal("New", current.GetProperty("name").GetString());
    }

    [Fact]
    public async Task Cannot_delete_a_brand_referenced_by_a_product()
    {
        var (uri, tag) = await CreateAsync("in-use");
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("""
            INSERT INTO "Products" ("Id", "BrandId", "Name", "Slug", "CreatedAt")
            VALUES (gen_random_uuid(), $1, 'Laptop', 'laptop', now())
            """, connection);
        command.Parameters.AddWithValue(Guid.Parse(uri.Segments[^1]));
        await command.ExecuteNonQueryAsync();

        await AssertProblemAsync(await fixture.WriteAsync(HttpMethod.Delete, uri, tag), HttpStatusCode.Conflict,
            "The brand is referenced by a product.", "Brand conflict");
        Assert.Equal(HttpStatusCode.OK, (await Client.GetAsync(uri)).StatusCode);
    }

    [Fact]
    public async Task List_is_bounded_sorted_by_slug_and_omits_descriptions()
    {
        await CreateAsync("000-b");
        await CreateAsync("000-a");
        var page = await Client.GetFromJsonAsync<JsonElement>($"{Route}?page=1&pageSize=1");
        var first = Assert.Single(page.GetProperty("items").EnumerateArray());
        Assert.Equal("000-a", first.GetProperty("slug").GetString());
        Assert.False(first.TryGetProperty("description", out _));
        var totalCount = page.GetProperty("totalCount").GetInt64();
        var totalPages = page.GetProperty("totalPages").GetInt64();

        Assert.True(totalCount >= 2);
        Assert.Equal(totalCount, totalPages);
        var next = await Client.GetFromJsonAsync<JsonElement>($"{Route}?page=2&pageSize=1");
        Assert.Equal("000-b", Assert.Single(next.GetProperty("items").EnumerateArray()).GetProperty("slug").GetString());
        await AssertProblemAsync(await Client.GetAsync($"{Route}?page=0"), HttpStatusCode.BadRequest);
        await AssertProblemAsync(await Client.GetAsync($"{Route}?pageSize=101"), HttpStatusCode.BadRequest);
        await AssertProblemAsync(await Client.GetAsync($"{Route}?page=2147483647"), HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Search_matches_name_or_slug_once_before_paging_and_ignores_description()
    {
        await CreateAsync("filter-a", "Unrelated", "Orchid");
        await CreateAsync("filter-b", "Wild ORCHID Labs");
        await CreateAsync("filter-c-orchid-shop", "Flowers");
        await CreateAsync("filter-d-orchid", "Orchid");
        await CreateAsync("filter-e", "Unrelated");

        var uri = $"{Route}?search=%20oRcHiD%20&pageSize=2";
        var first = await Client.GetFromJsonAsync<JsonElement>($"{uri}&page=1");
        Assert.Equal(["filter-b", "filter-c-orchid-shop"], Slugs(first));
        AssertPagination(first, page: 1, pageSize: 2, totalCount: 3, totalPages: 2);

        var last = await Client.GetFromJsonAsync<JsonElement>($"{uri}&page=2");
        Assert.Equal(["filter-d-orchid"], Slugs(last));
        AssertPagination(last, page: 2, pageSize: 2, totalCount: 3, totalPages: 2);
    }

    [Fact]
    public async Task Page_beyond_the_last_full_page_returns_empty_items_and_preserves_filtered_totals()
    {
        await CreateAsync("pagination-boundary-a");
        await CreateAsync("pagination-boundary-b");

        var page = await Client.GetFromJsonAsync<JsonElement>(
            $"{Route}?search=pagination-boundary&page=2&pageSize=2");

        Assert.Empty(Slugs(page));
        AssertPagination(page, page: 2, pageSize: 2, totalCount: 2, totalPages: 1);
    }

    [Theory]
    [InlineData("SỮA VIỆT", "sữa việt", "sua viet", "unicode")]
    [InlineData("Sale 10% Off", "10%", "Sale 100 Off", "percent")]
    [InlineData("Lab_A", "lab_a", "LabXA", "underscore")]
    [InlineData(@"A\B", @"a\b", "AB", "backslash")]
    [InlineData("O'Brien & Co", "o'brien &", "Brien", "punctuation")]
    public async Task Search_treats_the_term_as_literal_text(string name, string search, string other, string label)
    {
        var slug = $"literal-{label}";
        await CreateAsync(slug, name);
        await CreateAsync($"{slug}-other", other);

        var page = await Client.GetFromJsonAsync<JsonElement>($"{Route}?search={Uri.EscapeDataString(search)}");
        Assert.Equal([slug], Slugs(page));
        AssertPagination(page, page: 1, pageSize: 20, totalCount: 1, totalPages: 1);
    }

    [Fact]
    public async Task Search_returns_an_empty_page_for_no_match_and_uses_current_data_after_edits()
    {
        var (uri, tag) = await CreateAsync("rename-source", "FreshPapaya");
        var search = $"{Route}?search=freshpapaya";
        Assert.Equal(["rename-source"], Slugs(await Client.GetFromJsonAsync<JsonElement>(search)));
        using var response = await fixture.WriteAsync(HttpMethod.Put, uri, tag, new { name = "Changed", slug = "rename-source" });
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var page = await Client.GetFromJsonAsync<JsonElement>(search);
        Assert.Empty(Slugs(page));
        AssertPagination(page, page: 1, pageSize: 20, totalCount: 0, totalPages: 0);
    }

    [Fact]
    public async Task Search_preserves_the_unfiltered_list_for_blank_input()
    {
        await CreateAsync("blank-input");
        var all = await Client.GetFromJsonAsync<JsonElement>(Route);
        foreach (var search in new[] { "", "%20%09%20" })
        {
            var page = await Client.GetFromJsonAsync<JsonElement>($"{Route}?search={search}");
            Assert.True(JsonElement.DeepEquals(all, page));
        }
    }

    [Fact]
    public async Task Search_validates_the_trimmed_length_and_rejects_null_characters()
    {
        var slug = new string('z', 250);
        await CreateAsync(slug, "Boundary");
        var page = await Client.GetFromJsonAsync<JsonElement>($"{Route}?search=%20{slug}%20");
        Assert.Equal([slug], Slugs(page));
        await AssertProblemAsync(await Client.GetAsync($"{Route}?search={slug}z"), HttpStatusCode.BadRequest);
        await AssertProblemAsync(await Client.GetAsync($"{Route}?search=bad%00term"), HttpStatusCode.BadRequest);
    }

    private async Task<(Uri Uri, string Tag)> CreateAsync(string slug, string? name = null, string? description = null)
    {
        using var response = await Client.PostAsJsonAsync(Route, new { name = name ?? slug, slug, description });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (response.Headers.Location!, response.Headers.ETag!.Tag);
    }
}
