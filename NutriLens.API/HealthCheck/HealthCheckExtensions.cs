namespace NutriLens.API.HealthCheck
{
    internal static class HealthCheckExtensions
    {
        internal static void ConfigureHealthChecks(WebApplicationBuilder builder)
        {
            builder.Services.AddHealthChecks()
                .AddCheck<FoodCatalogReadinessCheck>(
                    "food_catalog_db",
                    tags: new[] { Program.HealthCheckTagReady },
                    timeout: TimeSpan.FromSeconds(15));
        }
    }
}
