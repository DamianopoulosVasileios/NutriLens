using NutriLens.FoodCatalog.Domain.Nutrients;

namespace NutriLens.FoodCatalog.Application.Nutrients.Contracts
{
    public interface INutrientRepository
    {
        void Add(Nutrient nutrient);
        void DeleteAll();
        Task<Nutrient?> GetbyId(long id, CancellationToken cancellationToken);
    }
}
