using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using OnnexRouterProvider.Data;
using OnnexRouterProvider.Data.Repositories;
using OnnexRouterProvider.Exceptions;
using OnnexRouterProvider.Managers;
using OnnexRouterProvider.Models;
using OnnexRouterProvider.Services;
using System.Runtime.CompilerServices;
using Yarp.ReverseProxy.Configuration;

namespace OnnexRouterProvider.Configurations
{
    public static class Extensions
    {
        public static void AddConfiguration(this IServiceCollection services, IConfiguration configuration)
        {
            services.AppDatabaseConfiguration(configuration);
            services.AddDIConfiguration();
            services.AddOpenIdConfiguration(configuration);
        }
        
        public static async Task<WebApplication> RunMigrationAsync(this WebApplication host)
        {
            using (var serviceScope = host.Services.GetRequiredService<IServiceScopeFactory>().CreateScope())
            {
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
            }

            return host;
        }

        public static void AddDIConfiguration(this IServiceCollection services)
        {
            services.AddTransient<IClustersManager, ClustersManager>();
            services.AddTransient<IClustersDestinationManager, ClustersDestinationManager>();
            services.AddTransient<IRouterManager, RouterManager>();
            services.AddTransient<IHealthCheckManager, HealthCheckManager>();
            services.AddTransient(typeof(IRepository<>), typeof(Repository<>));
            services.AddTransient<ICurrentUserContextService, CurrentUserContextService>();
            services.AddTransient<IReverseProxyConfigProviderManager, ReverseProxyConfigProviderManager>();
            services.AddSingleton<InMemoryConfigProvider>();
            services.AddTransient<IAuditService, AuditService>();
            services.AddHttpContextAccessor();
        }

        public static void AppDatabaseConfiguration(this IServiceCollection services, IConfiguration configuration)
        {
            var connectionString = configuration.GetValue<string>("ConnectionStrings:DefaultConnection")!;
            var serverVersion = ServerVersion.AutoDetect(connectionString);
            services.AddDbContextPool<AppDbContext>((serviceProvider, optionsBuilder) =>
            {
                optionsBuilder.UseMySql(connectionString, serverVersion)
                  .EnableDetailedErrors();
            });
        }

        public static void AddOpenIdConfiguration(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.Authority = configuration.GetValue<string>("SSOSettings:Issuer")!;
                    options.Audience = configuration.GetValue<string>("SSOSettings:Audience")!;
                    options.RequireHttpsMetadata = true;
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = false,
                        ValidateLifetime = true,
                        ValidIssuer = configuration.GetValue<string>("SSOSettings:Issuer")!,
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
                    policy.RequireAssertion(context =>
                    {
                        foreach (var claim in context.User.Claims)
                        {
                            if (claim.Type == Constants.ClaimTypeScope)
                            {
                                foreach (var scope in claim.Value.Split(' '))
                                {
                                    if (scope.Equals(Constants.AdminScope, StringComparison.CurrentCultureIgnoreCase))
                                    {
                                        return true;
                                    }
                                }
                            }
                        }
                        return false;
                    });
                });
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

        public static (RouteConfig[] routeConfig, ClusterConfig[] clusterConfig) GetRouteConfig(this IServiceCollection services)
        {
            var logger = services.BuildServiceProvider().GetRequiredService<ILoggerFactory>().CreateLogger(nameof(GetRouteConfig));
            try
            {
                var routeService = services.BuildServiceProvider().GetRequiredService<IReverseProxyConfigProviderManager>();

                var routeConfig = routeService.FetchActiveProxyConfigurationAsync().Result;

                return (routeConfig.routeConfig, routeConfig.clusterConfig);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, $"Error at {nameof(GetRouteConfig)}");
                return ([], []);
            }
        }
    }
}
