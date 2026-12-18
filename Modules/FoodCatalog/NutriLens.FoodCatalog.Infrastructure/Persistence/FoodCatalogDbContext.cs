using Microsoft.EntityFrameworkCore;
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
    }
}
