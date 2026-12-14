using System.ComponentModel;

namespace NutriLens.FoodCatalog.Domain.Nutrients
{
    public enum NutrientExceptionCodesWithDescriptions
    {
        CUSTOM_ERROR,
        [Description("Code cannot be null or whitespace.")]
        NUTRIENT_CODE_REQUIRED,
        [Description("Name cannot be null or whitespace.")]
        NUTRIENT_NAME_REQUIRED,
        [Description("Category must be a valid specified value.")]
        NUTRIENT_CATEGORY_INVALID,
        [Description("Canonical unit must be a valid specified value.")]
        NUTRIENT_UNIT_INVALID
    }
}
