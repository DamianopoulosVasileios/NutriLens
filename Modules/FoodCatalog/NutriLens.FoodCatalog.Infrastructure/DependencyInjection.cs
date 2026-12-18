using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NutriLens.FoodCatalog.Application.Nutrients.Contracts;
using NutriLens.FoodCatalog.Infrastructure.Persistence;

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
        }
    }
}
