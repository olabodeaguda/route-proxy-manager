using Microsoft.AspNetCore.Diagnostics;
using RouterProxyManager.Configurations;
using System.Text.Json.Serialization;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.ApplicationInsights.Extensibility;
using Microsoft.AspNetCore.HttpOverrides;
using RouterProxyManager.Managers;
using RouterProxyManager.Models;
using Yarp.ReverseProxy.Configuration;

var builder = WebApplication.CreateBuilder(args);
var env = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development";
var configuration = builder.Configuration
    .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
    .AddJsonFile($"appsettings.{env}.json", optional: true, reloadOnChange: true)
    .AddEnvironmentVariables()
    .Build();
builder.Services.AddConfiguration(builder.Configuration);
builder.Services.AddApplicationInsightsTelemetry();
builder.Services.AddSingleton<ITelemetryInitializer, HttpContextTelemetryInitializer>();

builder.Services.AddHealthChecks()
    .AddCheck<ProxyConfigHealthCheck>("proxy-config");

builder.Services.AddOpenApi();

await builder.Services.RunMigrationAsync();
var routeconfig = await builder.Services.GetRouteConfigAsync();

builder.Services.AddReverseProxy()
    .LoadFromMemory(routeconfig.routeConfig, routeconfig.clusterConfig)
     .ConfigureHttpClient((context, handler) =>
    {
        handler.SslOptions.RemoteCertificateValidationCallback = static (_, _, _, _) => true;
    });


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
    configureApplicationInsightsLoggerOptions: (options) =>
    {
        options.TrackExceptionsAsExceptionTelemetry = true;
        options.IncludeScopes = true;
        options.FlushOnDispose = true;
    }
);

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.Configure<Microsoft.AspNetCore.Http.Json.JsonOptions>(options =>
{
    ConfigureJsonSerialization(options.SerializerOptions);
});

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        ConfigureJsonSerialization(options.JsonSerializerOptions);
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var error = context.ModelState.SelectMany(x => x.Value!.Errors).FirstOrDefault()?.ErrorMessage;

        return new BadRequestObjectResult(Result.Fail(new Error("ValidationError",
            error ?? "One or more error occur")));
    };
});

var app = builder.Build();

var forwardedHeadersOptions = new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
};
// Trust Nginx forwarded headers in front of this app.
forwardedHeadersOptions.KnownIPNetworks.Clear();
forwardedHeadersOptions.KnownProxies.Clear();
app.UseForwardedHeaders(forwardedHeadersOptions);

app.UseExceptionHandler(options =>
{
    options.Run(async context =>
    {
        var exceptionHandler = app.Services.GetRequiredService<GlobalExceptionHandler>();
        await exceptionHandler.TryHandleAsync(context, context.Features.Get<IExceptionHandlerFeature>()?.Error!,
            CancellationToken.None);
    });
});

// Add correlation ID tracking
app.UseMiddleware<CorrelationIdMiddleware>();

// Add request/response logging
app.UseMiddleware<RequestResponseLoggingMiddleware>();
app.UseMiddleware<RequestTelemetryEnrichmentMiddleware>();

if (env == "Development")
{
    app.MapOpenApi();
    app.UseSwaggerUI(option =>
    {
        option.SwaggerEndpoint("/openapi/v1.json", "Onnex Router API");
        option.RoutePrefix = "swagger";
    });
}

app.UseHttpsRedirection();
app.UseCors("CorsPolicy");

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false
});
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = registration => registration.Name == "proxy-config"
});
app.MapHealthChecks("/health", new HealthCheckOptions
{
    Predicate = _ => false
});

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers().RequireAuthorization(Constants.PolicyAdmin);

app.MapReverseProxy(options =>
{
    options.UseLoadBalancing();
    options.UseSessionAffinity();
});

app.Run();

static void ConfigureJsonSerialization(JsonSerializerOptions options)
{
    options.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    options.Converters.Add(new JsonStringEnumConverter());
    options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
}
