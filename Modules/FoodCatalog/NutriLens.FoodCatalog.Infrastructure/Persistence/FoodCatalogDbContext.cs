using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using NutriLens.FoodCatalog.Application.Nutrients;
using NutriLens.FoodCatalog.Application.Nutrients.Contracts;
using NutriLens.FoodCatalog.Domain.Nutrients;
using NutriLens.FoodCatalog.Infrastructure.Persistence.Configurations;

namespace NutriLens.FoodCatalog.Infrastructure.Persistence
{
    public class FoodCatalogDbContext(DbContextOptions<FoodCatalogDbContext> options) : DbContext(options), IUnitOfWork
    {
        public DbSet<Nutrient> Nutrients => Set<Nutrient>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.HasDefaultSchema("FoodCatalog");
            modelBuilder.ApplyConfiguration(new NutrientConfiguration());
        }

        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                return await base.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (IsDuplicateNutrientCode(ex))
            {
                throw new DuplicateNutrientCodeException(ex);
            }
        }

        private static bool IsDuplicateNutrientCode(DbUpdateException ex)
        {
            if (ex.InnerException is SqlException sqlEx && sqlEx.Number == 2601)
            {
                return true;
            }
            return false;
        }
    }
}
