using NutriLens.FoodCatalog.Domain.Nutrients;
using System;
using System.Collections.Generic;
using System.Text;

namespace NutriLens.FoodCatalog.Application.Nutrients.Contracts
{
    public interface INutrientRepository
    {
        void Add(Domain.Nutrients.Nutrient nutrient);
    }

    public interface IUnitOfWork
    {
        Task<int> SaveChangesAsync(CancellationToken cancellationToken);
    }
}
