using Microsoft.Extensions.Diagnostics.HealthChecks;
using NutriLens.FoodCatalog.Application;
using NutriLens.FoodCatalog.Application.Nutrients.Contracts;
using NutriLens.FoodCatalog.Domain.Nutrients;
using NutriLens.FoodCatalog.Infrastructure.Integrations.Matvaretabellen;
using static NutriLens.API.Program;
using static NutriLens.FoodCatalog.Application.CreateNutrientHandler;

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

            app.MapDelete("/api/nutrients", async (
                CancellationToken cancellationToken,
                CreateNutrientHandler createNutrientHandler) =>
            {
                var result = await createNutrientHandler.DeleteAllNutrients(cancellationToken);
                return Results.Ok(result);
            });

            app.MapPost("/api/nutrients", async (
                CancellationToken cancellationToken,
                CreateNutrientHandler createNutrientHandler) =>
            {
                var result = await createNutrientHandler.AddNutrient(cancellationToken);
                return HandleResults(result);
            });

            app.MapGet("/api/nutrients/{id:long}", async (
                long id,
                CancellationToken cancellationToken,
                CreateNutrientHandler createNutrientHandler) =>
            {
                var result = await createNutrientHandler.GetbyId(id, cancellationToken);
                return HandleResults(result);
            });

            app.MapPost("GetDataFromExternalApi", async (
                FoodDataProviderClient client,
                INutrientRepository nutrientRepository,
                CancellationToken cancellationToken
                ) =>
            {
                var result1 = await client.GetNutrientsAsync(cancellationToken);
                var ex1 = Nutrient.Create("", "", NutrientCategory.Unspecified, NutrientUnit.Unspecified); // Nutrient.Create(result1.Nutrients[0].Code, .Nutrients[0].Name, result1.Nutrients[0].Category, result1.Nutrients[0].CanonicalUnit);
                nutrientRepository.Upsert(ex1, cancellationToken);
                var result2 = await client.GetFoodGroupsAsync(cancellationToken);
                var result3 = await client.GetFoodsAsync(cancellationToken);
                var result4 = await client.GetLangualAsync(cancellationToken);
                var result5 = await client.GetSourcesAsync(cancellationToken);
            }
            )
            .RequireRateLimiting("nutrient-import");

            //app.MapGet("/api/nutrients", GetNutrientsAsync)
            //    .WithRequestTimeout("nutrient-read");

        }

        private static IResult HandleResults(CreateNutrientResult result)
        {
            return result switch
            {
                NutrientCreated created => Results.Created(
                    $"/api/nutrients/{created.Id}",
                    new
                    {
                        created.Id
                    }),

                InvalidNutrientInput invalid => Results.Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Nutrient validation failed.",
                    extensions: new Dictionary<string, object?>
                    {
                        ["code"] = invalid.Code,
                        ["errors"] = invalid.Errors
                    }),

                DuplicateNutrientCode duplicate => Results.Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: "A nutrient with the same code already exists.",
                    extensions: new Dictionary<string, object?>
                    {
                        ["code"] = duplicate.Code
                    })
            };
        }
        private static IResult HandleResults(GetNutrientResult result)
        {
            return result switch
            {
                Nutrient nutrient => Results.Ok(new
                {
                    nutrient.Id,
                    nutrient.Code,
                    nutrient.Name,
                    Category = nutrient.Category.ToString(),
                    CanonicalUnit = nutrient.CanonicalUnit.ToString()
                }),
                NutrientNotFound _ => Results.NotFound(result.Value)
            };
        }
    }
}
