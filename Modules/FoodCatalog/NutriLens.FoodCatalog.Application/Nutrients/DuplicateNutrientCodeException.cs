namespace NutriLens.FoodCatalog.Application.Nutrients
{
    public sealed class DuplicateNutrientCodeException(Exception innerException) 
        : Exception("A nutrient with the same code already exists.", innerException)
    {

        public static string Code => "NUTRIENT_DUPLICATE_CODE";
    }
}
