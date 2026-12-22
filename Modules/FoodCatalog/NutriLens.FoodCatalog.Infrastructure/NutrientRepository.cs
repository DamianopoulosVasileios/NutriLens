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
        public void DeleteAll()
        {
            _dbContext.Nutrients.Select(n => n.Id).ToList().ForEach(id =>
            {
                var entity = _dbContext.Nutrients.Find(id);
                if (entity != null)
                {
                    _dbContext.Nutrients.Remove(entity);
                }
            });
        }

        public async Task<Nutrient?> GetbyId(long id, CancellationToken cancellationToken)
        {
            return await _dbContext.Nutrients.FindAsync([id], cancellationToken: cancellationToken);
        }
    }
}