using CatalogHub.Api.ExceptionHandlers;
using CatalogHub.Application;
using CatalogHub.Infrastructure;
using System.Diagnostics;
using Serilog;
using CatalogHub.Api.Http;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSerilog((services, loggerConfiguration) =>
{
    loggerConfiguration.ReadFrom.Configuration(builder.Configuration)
        .ReadFrom.Services(services)
        .Enrich.WithProperty("Environment", builder.Environment.EnvironmentName);

    if (builder.Configuration.GetValue<bool>("Seq:Enabled"))
    {
        var serverUrl = builder.Configuration["Seq:ServerUrl"];
        if (!Uri.TryCreate(serverUrl, UriKind.Absolute, out var uri) || (uri.Scheme != "http" && uri.Scheme != "https"))
            throw new InvalidOperationException("Seq server URL must be an absolute HTTP or HTTPS URL");

        loggerConfiguration.WriteTo.Seq(serverUrl!, apiKey: builder.Configuration["Seq:ApiKey"]);
    }
});

// Add services to the container.

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Extensions["traceId"] = Activity.Current?.TraceId.ToString() ?? context.HttpContext.TraceIdentifier;
    };
});

builder.Services.AddControllers();
builder.Services.AddApplicationDI();
builder.Services.AddInfrastructureDI(builder.Configuration);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.OperationFilter<ConcurrencyOpenApi>();
});
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi(options =>
{
    options.AddOperationTransformer((operation, context, _) =>
    {
        ConcurrencyOpenApi.Describe(
            operation,
            context.Description
        );

        return Task.CompletedTask;
    });
});

var app = builder.Build();

app.UseSerilogRequestLogging();
app.UseExceptionHandler();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
