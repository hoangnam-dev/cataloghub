using System.Net;
using System.Text.Json;
using CatalogHub.Api.Controllers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace CatalogHub.Api.IntegrationTests;

public sealed class GlobalExceptionHandlerTests(ErrorApiFactory factory)
    : IClassFixture<ErrorApiFactory>
{
    [Theory]
    [InlineData("application/json")]
    [InlineData("application/problem+json")]
    [InlineData("text/html")]
    public async Task Unhandled_exception_returns_safe_problem_details_with_trace_id(string accept)
    {
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });

        client.DefaultRequestHeaders.Accept.ParseAdd(accept);
        HttpResponseMessage? response = null;
        var exception = await Record.ExceptionAsync(async () =>
        {
            response = await client.GetAsync("/__tests/unhandled-error");
        });

        Assert.Null(exception);
        Assert.NotNull(response);
        using var receivedResponse = response;

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var body = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(body);
        var problem = document.RootElement;

        Assert.Equal(500, problem.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(problem.GetProperty("title").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(problem.GetProperty("traceId").GetString()));
        Assert.Matches("^[0-9a-f]{32}$", problem.GetProperty("traceId").GetString()!);
        Assert.False(problem.TryGetProperty("tracId", out _));
        Assert.DoesNotContain("Internal test failure", body);
        Assert.DoesNotContain(nameof(InvalidOperationException), body);
    }
}

public sealed class ErrorApiFactory : WebApplicationFactory<ProductController>
{
    protected override IHost CreateHost(IHostBuilder builder)
    {
        builder.ConfigureHostConfiguration(configuration =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "Host=127.0.0.1;Port=1;Database=cataloghub_tests;Username=cataloghub_tests;Timeout=1"
            });
        });

        return base.CreateHost(builder);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Production");
        builder.ConfigureLogging(logging => logging.ClearProviders().AddConsole());
        builder.ConfigureServices(services =>
        {
            services.AddControllers().AddApplicationPart(typeof(ErrorProbeController).Assembly);
        });
    }
}

[ApiController]
[Route("__tests/unhandled-error")]
public sealed class ErrorProbeController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        throw new InvalidOperationException($"Internal test failure {HttpContext.TraceIdentifier}");
    }
}
