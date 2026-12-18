using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using NutriLens.API.Endpoints;
using NutriLens.FoodCatalog.Application;
using NutriLens.FoodCatalog.Infrastructure;
using NutriLens.FoodCatalog.Infrastructure.Persistence;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Polly;
using Serilog;
using Serilog.Events;
using System.Diagnostics;
using static NutriLens.API.GlobalExceptionHandler;

namespace NutriLens.API;

public class Program
{
    internal const string HealthCheckTagReady = "ready";
    internal const string IdForTracing = "traceId";

    public static async Task Main(string[] args)
    {
        Log.Logger = new LoggerConfiguration()
            .WriteTo.Console()
            .CreateBootstrapLogger();

        try
        {
            var builder = WebApplication.CreateBuilder(args);

            ConfigureDependencyInjection(builder);
            ConfigureLogging(builder);
            ConfigureOptions(builder);
            ConfigureObservability(builder);

            HealthCheck.HealthCheckExtensions.ConfigureHealthChecks(builder);

            var connectionString = builder.Configuration.GetConnectionString("NutriLensDb")
                ?? throw new InvalidOperationException("NutriLensDb connection string is missing.");

            builder.Services.AddAuthorization();

            builder.Services.AddOpenApi();

            builder.Services.AddProblemDetails(options =>
            {
                options.CustomizeProblemDetails = context =>
                {
                    context.ProblemDetails.Extensions[IdForTracing] =
                        Activity.Current?.TraceId.ToString()
                        ?? context.HttpContext.TraceIdentifier;
                };
            });

            builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
            ConfigureRequestLimits(builder);
            ConfigureHttpClients(builder);

            builder.Services.ConfigureServices_Infrastructure(connectionString);
            builder.Services.ConfigureServices_Application();

            var app = builder.Build();

            Log.Information("Dependency injection container built successfully");

            ConfigurePipeline(app);

            MinimalApis.ConfigureMinimalApisEndpoints(app);

            await PerformStartupChecksAsync(app);

            app.Lifetime.ApplicationStarted.Register(() => Log.Information("NutriLens API started"));
            app.Lifetime.ApplicationStopping.Register(() => Log.Information("NutriLens API is stopping"));
            await app.RunAsync();
        }
        catch (Exception exception) when (exception is not HostAbortedException)
        {
            Log.Fatal(exception, "NutriLens API failed");
            throw;
        }
        finally
        {
            await Log.CloseAndFlushAsync();
        }
    }

    #region Before Build Configuration - Methods
    private static void ConfigureDependencyInjection(WebApplicationBuilder builder)
    {
        builder.Host.UseDefaultServiceProvider(options =>
        {
            options.ValidateOnBuild = true;
            options.ValidateScopes = true;
        });
    }

    private static void ConfigureLogging(WebApplicationBuilder builder)
    {
        builder.Services.AddSerilog((services, logger) =>
        {
            logger
                .ReadFrom.Configuration(builder.Configuration)
                .ReadFrom.Services(services)
                .Enrich.FromLogContext()
                .Enrich.WithProperty("Application", "NutriLens.API")
                .Enrich.WithProperty("Environment", builder.Environment.EnvironmentName);
        });
    }

    private static void ConfigureOptions(WebApplicationBuilder builder)
    {
        builder.Services
            .AddOptions<RuntimeDiagnosticsOptions>()
            .BindConfiguration("Diagnostics")
            .Validate(
                options => options.SlowRequestThresholdMs > 0,
                "Slow request threshold must be positive.")
            .ValidateOnStart();
    }

    private static void ConfigureObservability(WebApplicationBuilder builder)
    {
        var endpointValue = builder.Configuration["Observability:OtlpEndpoint"];

        var otlpEndpoint = string.IsNullOrWhiteSpace(endpointValue)
            ? null
            : new Uri(endpointValue, UriKind.Absolute);

        var consoleMetrics = builder.Configuration.GetValue<bool>("Observability:ConsoleMetrics");

        var telemetry = builder.Services
            .AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService("NutriLens.API"));

        telemetry.WithMetrics(metrics =>
        {
            metrics
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddRuntimeInstrumentation()
                .AddSqlClientInstrumentation();

            if (consoleMetrics)
            {
                metrics.AddConsoleExporter((_, readerOptions) =>
                {
                    readerOptions.PeriodicExportingMetricReaderOptions
                        .ExportIntervalMilliseconds = 30_000;
                });
            }

            if (otlpEndpoint is not null)
                metrics.AddOtlpExporter(options =>
                {
                    options.Endpoint = otlpEndpoint;
                });
        });

        if (otlpEndpoint is not null)
        {
            telemetry.WithTracing(tracing =>
            {
                tracing
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddSqlClientInstrumentation()
                    .AddOtlpExporter(options =>
                    {
                        options.Endpoint = otlpEndpoint;
                    });
            });
        }
    }

    private static void ConfigureRequestLimits(WebApplicationBuilder builder)
    {
        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.AddConcurrencyLimiter("nutrient-import", limiter =>
            {
                limiter.PermitLimit = 1;
                limiter.QueueLimit = 0;
            });
        });

        builder.WebHost.ConfigureKestrel(options =>
        {
            options.Limits.MaxRequestBodySize = 1 * 1024 * 1024;
        });

        builder.Services.AddRequestTimeouts(options =>
        {
            options.AddPolicy("nutrient-read", TimeSpan.FromSeconds(10));
        });
    }

    private static void ConfigureHttpClients(WebApplicationBuilder builder)
    {
        builder.Services
            .AddHttpClient("FoodDataProvider", client =>
            {
                var baseUrl = builder.Configuration["ExternalApis:FoodDataProvider:BaseUrl"]
                    ?? throw new InvalidOperationException(
                        "FoodDataProvider base URL is missing.");

                client.BaseAddress = new Uri(baseUrl, UriKind.Absolute);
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
    #endregion

    #region After Build Configuration - Methods
    private static async Task PerformStartupChecksAsync(WebApplication app)
    {
        var autoMigrate = app.Configuration.GetValue<bool>("Database:ApplyMigrationsOnStartup");

        if (autoMigrate && !app.Environment.IsDevelopment())
            throw new InvalidOperationException("Automatic migrations are only allowed in Development.");

        if (autoMigrate)
        {
            await using var scope = app.Services.CreateAsyncScope();

            var dbContext = scope.ServiceProvider.GetRequiredService<FoodCatalogDbContext>();

            using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));

            Log.Information("Applying pending database migrations");

            await dbContext.Database.MigrateAsync(timeout.Token);

            Log.Information("Database migration completed");
        }

        var healthCheckService = app.Services.GetRequiredService<HealthCheckService>();
        var report = await healthCheckService.CheckHealthAsync(registration => registration.Tags.Contains(HealthCheckTagReady));

        foreach (var entry in report.Entries)
        {
            if (entry.Value.Status == HealthStatus.Healthy)
            {
                Log.Information(
                    "Startup check {Name}: {Status}",
                    entry.Key,
                    entry.Value.Status);
            }
            else
            {
                Log.Warning(
                    entry.Value.Exception,
                    "Startup check {Name}: {Status} - {Description}",
                    entry.Key,
                    entry.Value.Status,
                    entry.Value.Description);
            }
        }
    }

    private static void ConfigurePipeline(WebApplication app)
    {
        app.UseRequestTimeouts();

        app.UseSerilogRequestLogging(options =>
        {
            options.GetLevel = GetRequestLogLevel;

            options.EnrichDiagnosticContext =
                (diagnosticContext, httpContext) =>
                {
                    diagnosticContext.Set(
                        IdForTracing,
                        Activity.Current?.TraceId.ToString()
                        ?? httpContext.TraceIdentifier);
                };
        });

        app.UseExceptionHandler();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            ConfigureSwaggerUI(app);
        }

        app.UseHttpsRedirection();

        app.UseAuthorization();

        app.UseRateLimiter();


        static void ConfigureSwaggerUI(WebApplication app)
        {
            app.UseSwaggerUI(options =>
            {
                options.SwaggerEndpoint("/openapi/v1.json", "NutriLens API v1");

                options.EnableTryItOutByDefault();
                options.RoutePrefix = "swagger";
                options.DocumentTitle = "NutriLens API Documentation";

                options.DisplayRequestDuration();
                options.EnableFilter();
                options.EnableDeepLinking();
                options.DocExpansion(Swashbuckle.AspNetCore.SwaggerUI.DocExpansion.None);
            });
        }

        static LogEventLevel GetRequestLogLevel(HttpContext context, double elapsedMs, Exception? exception)
        {
            if (exception is not null || context.Response.StatusCode >= 500)
                return LogEventLevel.Error;

            if (context.Request.Path.StartsWithSegments("/health"))
                return LogEventLevel.Debug;

            var threshold = 1000;

            try
            {
                threshold = context.RequestServices
                    .GetRequiredService<IOptionsMonitor<RuntimeDiagnosticsOptions>>()
                    .CurrentValue
                    .SlowRequestThresholdMs;
            }
            catch (OptionsValidationException)
            {
                Log.Warning("Failed to read SlowRequestThresholdMs from configuration. Using default value of {Threshold} ms.", threshold);
            }

            return elapsedMs >= threshold
                ? LogEventLevel.Warning
                : LogEventLevel.Information;
        }
    }
    #endregion

}

