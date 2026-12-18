using System.Text;

namespace NutriLens.FoodCatalog.Domain.Nutrients
{
    public sealed class Nutrient
    {
        public const int CodeMaxLength = 64;
        public const int NameMaxLength = 200;
        public const int CategoryMaxLength = 50;
        public const int CanonicalUnitMaxLength = 50;
        private Nutrient(string code, string name, NutrientCategory category, NutrientUnit canonicalUnit)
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
            var normalizedCode = (code ?? string.Empty).Trim().ToUpperInvariant();
            var normalizedName = (name ?? string.Empty).Trim();

            var errors = new List<NutrientValidationError>();
            if (normalizedCode.IsNullOrWhiteSpace())
                errors.Add(NutrientValidationErrorCode.CodeRequired);
            if (normalizedCode.Length > CodeMaxLength)
                errors.Add(NutrientValidationErrorCode.CodeTooLong);
            if (normalizedName.IsNullOrWhiteSpace())
                errors.Add(NutrientValidationErrorCode.NameRequired);
            if (normalizedName.Length > NameMaxLength)
                errors.Add(NutrientValidationErrorCode.NameTooLong);
            if (!Enum.IsDefined(category) || category == NutrientCategory.Unspecified)
                errors.Add(NutrientValidationErrorCode.CategoryInvalid);
            if (!Enum.IsDefined(canonicalUnit) || canonicalUnit == NutrientUnit.Unspecified)
                errors.Add(NutrientValidationErrorCode.UnitInvalid);

            if (errors.Count > 0)
                throw new NutrientValidationException(errors);

            return new Nutrient(
                normalizedCode,
                normalizedName,
                category,
                canonicalUnit
            );
        }
    }
}
