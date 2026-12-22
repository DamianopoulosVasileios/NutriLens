namespace NutriLens.FoodCatalog.Application.Nutrients
{
    public sealed class NutrientNotFoundException(Exception innerException)
        : Exception("The requested nutrient was not found.", innerException)
    {

        public static string Code => "NUTRIENT_NOT_FOUND";
    }
}
