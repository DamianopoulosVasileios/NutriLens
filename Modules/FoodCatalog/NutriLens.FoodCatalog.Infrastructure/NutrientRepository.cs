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
        public async Task<bool> Upsert(Nutrient nutrient, CancellationToken cancellationToken)
        {
            try
            {
                var existingNutrient = await _dbContext.Nutrients.FindAsync([nutrient.Id], cancellationToken: cancellationToken);
                if (existingNutrient != null)
                {
                    _dbContext.Entry(existingNutrient)
                        .CurrentValues.SetValues(new
                        {
                            nutrient.Code,
                            nutrient.Name
                        });

                    return false;
                }
                else
                {
                    _dbContext.Nutrients.Add(nutrient);
                    return true;
                }
            }
            catch (Exception ex)
            {
                // TODO log
                throw new InvalidOperationException("An error occurred while upserting the nutrient.", ex);
            }
    }
}