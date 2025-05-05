using Microsoft.AspNetCore.Diagnostics;
using OnnexRouterProvider.Configurations;
using System.Text.Json.Serialization;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using OnnexRouterProvider.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddConfiguration(builder.Configuration);

builder.Services.AddOpenApi();

await builder.Services.RunMigrationAsync();
var routeconfig = builder.Services.GetRouteConfig();
builder.Services.AddReverseProxy().LoadFromMemory(routeconfig.routeConfig,routeconfig.clusterConfig);
builder.Services.AddApplicationInsightsTelemetry();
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
    option.RoutePrefix = string.Empty;
});

app.UseHttpsRedirection();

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