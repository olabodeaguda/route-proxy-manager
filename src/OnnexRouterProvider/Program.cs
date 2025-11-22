using Microsoft.AspNetCore.Diagnostics;
using OnnexRouterProvider.Configurations;
using System.Text.Json.Serialization;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using OnnexRouterProvider.Models;
using System.Configuration;

var builder = WebApplication.CreateBuilder(args);
var env = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development";
var configuration = builder.Configuration
    .AddJsonFile($"appsettings.{env}.json", optional: true, reloadOnChange: true)
    .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
    .AddEnvironmentVariables()
    .Build();
builder.Services.AddConfiguration(builder.Configuration);
builder.Services.AddApplicationInsightsTelemetry();

builder.Services.AddHealthChecks()
    .AddCheck<ProxyConfigHealthCheck>("proxy-config");

builder.Services.AddOpenApi();

await builder.Services.RunMigrationAsync();
var routeconfig = builder.Services.GetRouteConfig();
builder.Services.AddReverseProxy().LoadFromMemory(routeconfig.routeConfig,routeconfig.clusterConfig);
builder.Services.AddCors(options =>
{
    options.AddPolicy("CorsPolicy", corsPolicyBuilder => corsPolicyBuilder
    .WithOrigins((configuration.GetValue<string>("AllowedHosts")?.Split(",")) ?? ["*"])
           .AllowAnyOrigin()
                  .AllowAnyMethod()
                         .AllowAnyHeader());
});

builder.Logging.AddApplicationInsights(
        configureTelemetryConfiguration: (config) =>
            config.ConnectionString = configuration.GetValue<string>("ApplicationInsights:ConnectionString"),
            configureApplicationInsightsLoggerOptions: (options) => { }
    );

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        string? error = context.ModelState.SelectMany(x => x.Value!.Errors).FirstOrDefault()?.ErrorMessage;

        return new BadRequestObjectResult(Result.Fail(new Error("ValidationError", error ?? "One or more error occur")));
    };
});

var app = builder.Build();

app.MapOpenApi();
app.UseSwaggerUI(option =>
{
    option.SwaggerEndpoint("/openapi/v1.json", "Onnex Router API");
    option.RoutePrefix = "swagger";
});

app.UseHttpsRedirection();
app.UseCors("CorsPolicy");

app.MapHealthChecks("/health");

app.UseAuthorization();

app.MapControllers();
app.UseExceptionHandler(options =>
{
    options.Run(async context =>
    {
        var exceptionHandler = app.Services.GetRequiredService<GlobalExceptionHandler>();
        await exceptionHandler.TryHandleAsync(context, context.Features.Get<IExceptionHandlerFeature>()?.Error!, CancellationToken.None);
    });
});

app.MapReverseProxy(options =>
{
    options.UseLoadBalancing();
    options.UseSessionAffinity();
});

app.Run();