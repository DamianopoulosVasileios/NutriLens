using System.ComponentModel;

namespace NutriLens.FoodCatalog.Domain.Nutrients
{
    public static class NutrientValidationErrorCode
    {
        public static readonly NutrientValidationError CodeRequired =
            new("NUTRIENT_CODE_REQUIRED",
                "Code cannot be null or whitespace.");

        public static readonly NutrientValidationError NameRequired =
            new("NUTRIENT_NAME_REQUIRED",
                "Name cannot be null or whitespace.");

        public static readonly NutrientValidationError CategoryInvalid =
            new("NUTRIENT_CATEGORY_INVALID",
                "Category must be a valid specified value.");

        public static readonly NutrientValidationError UnitInvalid =
            new("NUTRIENT_UNIT_INVALID",
                "Canonical unit must be a valid specified value.");

        public static readonly NutrientValidationError CodeTooLong =
            new("NUTRIENT_CODE_TOO_LONG",
                "Code cannot exceed the maximum length.");

        public static readonly NutrientValidationError NameTooLong =
            new("NUTRIENT_NAME_TOO_LONG",
                "Name cannot exceed the maximum length.");
    }
}
