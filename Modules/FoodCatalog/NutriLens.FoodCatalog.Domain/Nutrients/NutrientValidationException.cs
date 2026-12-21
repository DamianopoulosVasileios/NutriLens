namespace NutriLens.FoodCatalog.Domain.Nutrients
{
    public sealed class NutrientValidationException(IReadOnlyList<NutrientValidationError> errors) : Exception("Nutrient validation failed.")
    {
        public static string Code => "NUTRIENT_VALIDATION_FAILED";

        public IReadOnlyList<NutrientValidationError> Errors { get; } = Array.AsReadOnly(errors.ToArray());
    }
    public sealed record NutrientValidationError
    {
        private NutrientValidationError(string code, string message)
        {
            Code = code;
            Message = message;
        }

        public string Code { get; }
        public string Message { get; }

        public static NutrientValidationError CodeRequired { get; } =
            new("NUTRIENT_CODE_REQUIRED",
                "Code cannot be null or whitespace.");

        public static NutrientValidationError NameRequired { get; } =
            new("NUTRIENT_NAME_REQUIRED",
                "Name cannot be null or whitespace.");

        public static NutrientValidationError CategoryInvalid { get; } =
            new("NUTRIENT_CATEGORY_INVALID",
                "Category must be a valid specified value.");

        public static NutrientValidationError UnitInvalid { get; } =
            new("NUTRIENT_UNIT_INVALID",
                "Canonical unit must be a valid specified value.");

        public static NutrientValidationError CodeTooLong { get; } =
            new("NUTRIENT_CODE_TOO_LONG",
                "Code cannot exceed the maximum length.");

        public static NutrientValidationError NameTooLong { get; } =
            new("NUTRIENT_NAME_TOO_LONG",
                "Name cannot exceed the maximum length.");
    }
}
