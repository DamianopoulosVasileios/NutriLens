using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NutriLens.FoodCatalog.Domain.Nutrients;

namespace NutriLens.FoodCatalog.Infrastructure.Persistence.Configurations
{
    public sealed class NutrientConfiguration : IEntityTypeConfiguration<Nutrient>
    {
        public void Configure(EntityTypeBuilder<Nutrient> builder)
        {
            builder.ToTable("Nutrients", table =>
            {
                table.HasCheckConstraint(
                    $"CK_Nutrients_{nameof(Nutrient.Category)}",
                    $"{nameof(Nutrient.Category)} IN ({ConfigurationHelpers.GetAllowedEnumValues(NutrientCategory.Unspecified)})");

                table.HasCheckConstraint(
                    $"CK_Nutrients_{nameof(Nutrient.CanonicalUnit)}",
                    $"{nameof(Nutrient.CanonicalUnit)} IN ({ConfigurationHelpers.GetAllowedEnumValues(NutrientUnit.Unspecified)})");
            });

            builder.HasKey(n => n.Id);

            builder.Property(n => n.Id)
                .ValueGeneratedOnAdd();

            builder
                .HasIndex(n => n.Code)
                .HasDatabaseName("UX_Nutrients_Code")
                .IsUnique();

            builder.Property(n => n.Code)
                .IsRequired()
                .HasMaxLength(Nutrient.CodeMaxLength);

            builder.Property(n => n.Name)
                .IsRequired()
                .HasMaxLength(Nutrient.NameMaxLength);

            builder.Property(n => n.Category)
                .HasConversion<string>()
                .HasMaxLength(Nutrient.CategoryMaxLength);

            builder.Property(n => n.CanonicalUnit)
                .HasConversion<string>()
                .HasMaxLength(Nutrient.CanonicalUnitMaxLength);

            //shadow property for concurrency token
            builder.Property<byte[]>("RowVersion")
                .IsRowVersion()
                .IsRequired();
        }
    }
}
