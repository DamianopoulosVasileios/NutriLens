using System.Text;

namespace NutriLens.FoodCatalog.Domain.Nutrients
{
    public sealed class Nutrient
    {
        public Nutrient() { }
        public Nutrient(string code, string name, NutrientCategory category, NutrientUnit canonicalUnit)
        {
            Code = code;
            Name = name;
            Category = category;
            CanonicalUnit = canonicalUnit;
        }

        public long Id { get; private set; }
        public string Code { get; private set; } = string.Empty;
        public string Name { get; private set; } = string.Empty;
        public NutrientCategory Category { get; private set; }
        public NutrientUnit CanonicalUnit { get; private set; }

        public static Nutrient Create(
            string code,
            string name,
            NutrientCategory category,
            NutrientUnit canonicalUnit)
        {
            var errors = new List<NutrientValidationError>();
            if (code.IsNullOrWhiteSpace())
                errors.Add(new NutrientValidationError(NutrientExceptionCodesWithDescriptions.NUTRIENT_CODE_REQUIRED));
            if (name.IsNullOrWhiteSpace())
                errors.Add(new NutrientValidationError(NutrientExceptionCodesWithDescriptions.NUTRIENT_NAME_REQUIRED));
            if (!Enum.IsDefined(category) || category == NutrientCategory.Unspecified)
                errors.Add(new NutrientValidationError(NutrientExceptionCodesWithDescriptions.NUTRIENT_CATEGORY_INVALID));
            if (!Enum.IsDefined(canonicalUnit) || canonicalUnit == NutrientUnit.Unspecified)
                errors.Add(new NutrientValidationError(NutrientExceptionCodesWithDescriptions.NUTRIENT_UNIT_INVALID));

            if (errors.Count > 0)
                throw new NutrientValidationException(errors);

            return new Nutrient(
                code.Trim().ToUpperInvariant(),
                name.Trim().ToUpperInvariant(),
                category,
                canonicalUnit
            );
        }
    }
}
