using NutriLens.FoodCatalog.Application.Nutrients.Contracts;
using NutriLens.FoodCatalog.Domain.Nutrients;
using NutriLens.FoodCatalog.Infrastructure.Persistence;

namespace NutriLens.FoodCatalog.Infrastructure
{
    internal class NutrientRepository(FoodCatalogDbContext dbContext) : INutrientRepository
    {
        private readonly FoodCatalogDbContext _dbContext = dbContext 
            ?? throw new ArgumentNullException(nameof(dbContext));

        public void Add(Nutrient nutrient)
        {
            _dbContext.Nutrients.Add(nutrient);
        }
    }
}