using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using NutriLens.FoodCatalog.Application.Nutrients.Contracts;
using NutriLens.FoodCatalog.Infrastructure.Integrations.Matvaretabellen;
using NutriLens.FoodCatalog.Infrastructure.Persistence;
using Polly;

namespace NutriLens.FoodCatalog.Infrastructure
{
    public static class DependencyInjection
    {
        public static void ConfigureServices_Infrastructure(this IServiceCollection services, string connectionString)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

            services.AddScoped<INutrientRepository, NutrientRepository>();

            services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<FoodCatalogDbContext>());

            services.AddDbContext<FoodCatalogDbContext>(options =>
            {
                options.UseSqlServer(connectionString, sql =>
                {
                    sql.EnableRetryOnFailure();
                    sql.CommandTimeout(30);
                    sql.MigrationsHistoryTable(
                        "__EFMigrationsHistory",
                        "FoodCatalog");
                });
                options.EnableDetailedErrors();
            });

            ConfigureHttpClients(services);
        }

        private static void ConfigureHttpClients(IServiceCollection services)
        {
            services
                .AddHttpClient<FoodDataProviderClient>("FoodDataProvider", (sp, httpClient) =>
                {
                    var configuration = sp.GetRequiredService<IConfiguration>();
                    var baseUrl = configuration["ExternalApis:FoodDataProvider:BaseUrl"]
                        ?? throw new InvalidOperationException("FoodDataProvider base URL is missing.");

                    httpClient.BaseAddress = new Uri(baseUrl, UriKind.Absolute);
                })
                .UseSocketsHttpHandler((handler, _) =>
                {
                    handler.PooledConnectionLifetime = TimeSpan.FromMinutes(2);
                })
                .SetHandlerLifetime(Timeout.InfiniteTimeSpan)
                .AddStandardResilienceHandler(options =>
                {
                    options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(3);
                    options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(30);

                    options.Retry.MaxRetryAttempts = 2;
                    options.Retry.Delay = TimeSpan.FromMilliseconds(300);
                    options.Retry.BackoffType = DelayBackoffType.Exponential;
                    options.Retry.UseJitter = true;
                    options.Retry.DisableForUnsafeHttpMethods();

                    options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(30);
                    options.CircuitBreaker.MinimumThroughput = 10;
                    options.CircuitBreaker.FailureRatio = 0.50;
                    options.CircuitBreaker.BreakDuration = TimeSpan.FromSeconds(20);
                });
        }
    }
}
