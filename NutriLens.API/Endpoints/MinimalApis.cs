using Microsoft.Extensions.Diagnostics.HealthChecks;
using NutriLens.FoodCatalog.Application;

namespace NutriLens.API.Endpoints
{
    internal static class MinimalApis
    {
        internal const string HealthCheckTagReady = "ready";
        internal static void ConfigureMinimalApisEndpoints(WebApplication app)
        {
            app.MapGet("/health/live", (HttpContext httpContext) =>
            {
                httpContext.Response.Headers.CacheControl = "no-store";
                return Results.Text("Healthy", "text/plain");
            })
            .WithTags("Health")
            .Produces<string>(StatusCodes.Status200OK, "text/plain");

            app.MapGet("/health/ready", async (
                HttpContext httpContext,
                HealthCheckService healthChecks,
                CancellationToken cancellationToken) =>
            {
                var report = await healthChecks.CheckHealthAsync(registration => registration.Tags.Contains(HealthCheckTagReady), cancellationToken);

                var statusCode = report.Status == HealthStatus.Unhealthy
                    ? StatusCodes.Status503ServiceUnavailable
                    : StatusCodes.Status200OK;

                httpContext.Response.Headers.CacheControl = "no-store";

                return Results.Text(report.Status.ToString(), "text/plain", statusCode: statusCode);
            })
            .WithTags("Health")
            .Produces<string>(StatusCodes.Status200OK, "text/plain")
            .Produces<string>(StatusCodes.Status503ServiceUnavailable, "text/plain");

            app.MapPost("/api/nutrients", async (
                CancellationToken cancellationToken,
                CreateNutrientHandler createNutrientHandler) =>
            {
                await createNutrientHandler.AddNutrient(cancellationToken);
                return Results.Ok();
            });

            //app.MapPost("/api/nutrients/import", ImportNutrientsAsync) //HANDLER'S NAME
            //    .RequireRateLimiting("nutrient-import");

            //app.MapGet("/api/nutrients", GetNutrientsAsync)
            //    .WithRequestTimeout("nutrient-read");
        }
    }
}
