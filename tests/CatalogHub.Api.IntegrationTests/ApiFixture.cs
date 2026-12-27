using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CatalogHub.Api.Controllers;
using CatalogHub.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using Xunit;

namespace CatalogHub.Api.IntegrationTests;

public sealed class ApiFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer database = new PostgreSqlBuilder("postgres:17").Build();
    private WebApplicationFactory<BrandController>? factory;

    public HttpClient Client { get; private set; } = null!;
    public string ConnectionString => database.GetConnectionString();

    public async Task InitializeAsync()
    {
        await database.StartAsync();
        factory = new WebApplicationFactory<BrandController>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("ConnectionStrings:DefaultConnection", ConnectionString);
            builder.UseSetting("Seq:Enabled", "false");
        });

        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(ConnectionString, context.Database.GetConnectionString());
        await context.Database.MigrateAsync();
        Client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
    }

    public HttpClient CreateClientWithClock(TimeProvider clock) =>
        factory!.WithWebHostBuilder(builder =>
                builder.ConfigureServices(services => services.AddSingleton(clock)))
            .CreateClient(new() { BaseAddress = new Uri("https://localhost") });

    public async Task<Guid> CreateBrandAsync(string slug)
    {
        using var response = await Client.PostAsJsonAsync("/api/brands", new { name = slug, slug });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    public async Task<HttpResponseMessage> WriteAsync(HttpMethod method, Uri uri, string tag, object? body = null)
    {
        using var request = new HttpRequestMessage(method, uri);
        Assert.True(request.Headers.TryAddWithoutValidation("If-Match", tag));
        if (body is not null)
            request.Content = JsonContent.Create(body);

        return await Client.SendAsync(request);
    }

    public async Task DisposeAsync()
    {
        if (factory is not null)
            await factory.DisposeAsync();

        await database.DisposeAsync();
    }
}
