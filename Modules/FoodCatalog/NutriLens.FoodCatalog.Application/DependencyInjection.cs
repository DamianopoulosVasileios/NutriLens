using Microsoft.Extensions.DependencyInjection;

namespace NutriLens.FoodCatalog.Application
{
    public static class DependencyInjection
    {
        public static void ConfigureServices_Application(this IServiceCollection services)
        {
            ArgumentNullException.ThrowIfNull(services);

            services.AddScoped<CreateNutrientHandler>();
        }
    }
}
