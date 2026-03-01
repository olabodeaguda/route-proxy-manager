using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using RouterProxyManager.Data;
using RouterProxyManager.Data.Repositories;
using RouterProxyManager.Exceptions;
using RouterProxyManager.Managers;
using RouterProxyManager.Models;
using RouterProxyManager.Services;
using Yarp.ReverseProxy.Configuration;

namespace RouterProxyManager.Configurations
{
    public static class Extensions
    {
        public static void AddConfiguration(this IServiceCollection services, IConfiguration configuration)
        {
            services.AppDatabaseConfiguration(configuration);
            services.AddDiConfiguration();
            services.AddOpenIdConfiguration(configuration);
        }
        
        public static async Task<WebApplication> RunMigrationAsync(this WebApplication host)
        {
            using var serviceScope = host.Services.GetRequiredService<IServiceScopeFactory>().CreateScope();
            var logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("OnnexRouter");
            try
            {
                var context = serviceScope.ServiceProvider.GetRequiredService<AppDbContext>();
                await context.Database.MigrateAsync();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, $"Error at {nameof(RunMigrationAsync)}");
            }

            return host;
        }

        private static void AddDiConfiguration(this IServiceCollection services)
        {
            services.AddTransient<IClustersManager, ClustersManager>();
            services.AddTransient<IClustersDestinationManager, ClustersDestinationManager>();
            services.AddTransient<IRouterManager, RouterManager>();
            services.AddTransient<IHealthCheckManager, HealthCheckManager>();
            services.AddTransient(typeof(IRepository<>), typeof(Repository<>));
            services.AddTransient<ICurrentUserContextService, CurrentUserContextService>();
            services.AddTransient<IReverseProxyConfigProviderManager, ReverseProxyConfigProviderManager>();
            services.AddTransient<IAuditService, AuditService>();
            services.AddSingleton<ICustomTelemetryService, CustomTelemetryService>();
            services.AddHttpContextAccessor();
        }

        private static void AppDatabaseConfiguration(this IServiceCollection services, IConfiguration configuration)
        {
            var connectionString = configuration.GetValue<string>("ConnectionStrings:DefaultConnection")!;
            services.AddDbContextPool<AppDbContext>((optionsBuilder) =>
            {
                optionsBuilder.UseNpgsql(connectionString, npgsqlOptions =>
                {
                    npgsqlOptions.CommandTimeout(5); // Reduced from 30 to 5 seconds
                    npgsqlOptions.EnableRetryOnFailure(
                        maxRetryCount: 2, // Reduced from 3 to 2
                        maxRetryDelay: TimeSpan.FromSeconds(2), // Reduced from 5 to 2 seconds
                        errorCodesToAdd: null);
                })
                .EnableDetailedErrors()
                .EnableSensitiveDataLogging(false);
            });
        }

        private static void AddOpenIdConfiguration(this IServiceCollection services, IConfiguration configuration)
        {
            var configuredScopes = GetConfiguredScopes(configuration);

            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.Authority = configuration.GetValue<string>("SSOSettings:Issuer")!;
                    options.Audience = configuration.GetValue<string>("SSOSettings:Audience")!;
                    options.RequireHttpsMetadata = true;
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidIssuer = configuration.GetValue<string>("SSOSettings:Issuer")!,
                        ValidAudience = configuration.GetValue<string>("SSOSettings:Audience")!,
                        IssuerSigningKeyResolver = (token, securityToken, kid, parameters) =>
                        {
                            // Custom logic to retrieve signing keys, e.g., from the SSO's JWKS endpoint
                            // This is a placeholder and should be implemented according to your SSO's specifications
                            return new List<SecurityKey>();
                        }
                    };
                    options.Events = new JwtBearerEvents
                    {
                        OnAuthenticationFailed = context =>
                        {
                            if (!context.Response.HasStarted)
                            {
                                context.Response.StatusCode = 401;
                                context.Response.ContentType = "application/json";
                                var errorResponse = Result.Fail(AuthorizationError.AuthenticationFailed);
                                return context.Response.WriteAsJsonAsync(errorResponse);
                            }
                            return Task.CompletedTask;
                        },
                        OnChallenge = context =>
                        {
                            if (!context.Response.HasStarted)
                            {
                                context.HandleResponse();
                                context.Response.StatusCode = 401;
                                context.Response.ContentType = "application/json";
                                var errorResponse = Result.Fail(AuthorizationError.AuthenticationRequired);
                                return context.Response.WriteAsJsonAsync(errorResponse);
                            }
                            return Task.CompletedTask;
                        },
                        OnForbidden = context =>
                        {
                            if (!context.Response.HasStarted)
                            {
                                context.Response.StatusCode = 403;
                                context.Response.ContentType = "application/json";
                                var errorResponse = Result.Fail(AuthorizationError.Forbidden);
                                return context.Response.WriteAsJsonAsync(errorResponse);
                            }
                            return Task.CompletedTask;
                        }
                    };
                });

            services.AddAuthorizationBuilder()
                .AddPolicy(Constants.PolicyAdmin, policy =>
                {
                    policy.RequireAuthenticatedUser();
                    policy.RequireAssertion(context => HasScopeAccess(context, configuredScopes));
                });
        }

        private static HashSet<string> GetConfiguredScopes(IConfiguration configuration)
        {
            var scopes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var scopesValue = configuration.GetValue<string>("SSOSettings:Scopes");
            if (!string.IsNullOrWhiteSpace(scopesValue))
            {
                foreach (var scope in scopesValue.Split([' ', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    scopes.Add(scope);
                }
            }

            var scopeValue = configuration.GetValue<string>("SSOSettings:Scope");
            if (!string.IsNullOrWhiteSpace(scopeValue))
            {
                foreach (var scope in scopeValue.Split([' ', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    scopes.Add(scope);
                }
            }

            return scopes;
        }

        private static bool HasScopeAccess(AuthorizationHandlerContext context, HashSet<string> configuredScopes)
        {
            var tokenScopes = context.User.Claims
                .Where(claim => claim.Type == Constants.ClaimTypeScope)
                .SelectMany(claim => claim.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            if (tokenScopes.Count == 0 || configuredScopes.Count == 0)
            {
                return false;
            }

            if (!tokenScopes.Overlaps(configuredScopes))
            {
                return false;
            }

            var method = GetRequestMethod(context.Resource);
            if (string.IsNullOrWhiteSpace(method))
            {
                return false;
            }

            if (HttpMethods.IsOptions(method))
            {
                // Allow preflight requests to pass.
                return true;
            }

            if (HttpMethods.IsGet(method) || HttpMethods.IsHead(method))
            {
                return true;
            }

            return tokenScopes.Contains(Constants.FullAccessScope);
        }

        private static string? GetRequestMethod(object? resource)
        {
            return resource switch
            {
                HttpContext httpContext => httpContext.Request.Method,
                AuthorizationFilterContext filterContext => filterContext.HttpContext.Request.Method,
                _ => null
            };
        }


        public static async Task RunMigrationAsync(this IServiceCollection services)
        {
            var serviceProvider = services.BuildServiceProvider();
            var logger = serviceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(RunMigrationAsync));
                try
                {
                    var context = serviceProvider.GetRequiredService<AppDbContext>();
                    await context.Database.MigrateAsync();
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, $"Error at {nameof(RunMigrationAsync)}");
                }
        }

        public static async Task<(RouteConfig[] routeConfig, ClusterConfig[] clusterConfig)> GetRouteConfigAsync(this IServiceCollection services)
        {
            var logger = services.BuildServiceProvider().GetRequiredService<ILoggerFactory>().CreateLogger(nameof(GetRouteConfigAsync));
            try
            {
                var routeService = services.BuildServiceProvider().GetRequiredService<IReverseProxyConfigProviderManager>();

                // Add timeout to prevent indefinite hanging
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                var routeConfig = await routeService.FetchActiveProxyConfigurationAsync().WaitAsync(cts.Token);

                logger.LogInformation("Successfully loaded {RouteCount} routes and {ClusterCount} clusters", 
                    routeConfig.routeConfig.Length, routeConfig.clusterConfig.Length);
                
                return (routeConfig.routeConfig, routeConfig.clusterConfig);
            }
            catch (OperationCanceledException)
            {
                logger.LogWarning("Timeout loading route configuration. Starting with empty configuration.");
                return ([], []);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, $"Error at {nameof(GetRouteConfigAsync)}. Starting with empty configuration.");
                return ([], []);
            }
        }
    }
}
