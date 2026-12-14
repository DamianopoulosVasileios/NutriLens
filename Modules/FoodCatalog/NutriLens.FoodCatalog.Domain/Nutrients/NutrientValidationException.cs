namespace NutriLens.FoodCatalog.Domain.Nutrients
{
    public sealed class NutrientValidationException(IReadOnlyList<NutrientValidationError> errors) : Exception("Nutrient validation failed.")
    {
        public const string Code = "NUTRIENT_VALIDATION_FAILED";

        public IReadOnlyList<NutrientValidationError> Errors { get; } = Array.AsReadOnly(errors.ToArray());
    }

    public sealed record NutrientValidationError(string Code, string Message);
}
