using System;
using System.Collections.Generic;
using System.Text;

namespace NutriLens.FoodCatalog.Application.Nutrients.Contracts
{
    public interface IUnitOfWork
    {
        Task<int> SaveChangesAsync(CancellationToken cancellationToken);
    }
}
