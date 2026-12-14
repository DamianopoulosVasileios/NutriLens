namespace NutriLens.FoodCatalog.Domain.Nutrients
{
    internal static class Extensions
    {
        public static bool IsEqualsCaseInsensitive(this string? str1, string? str2)
        {
            return string.Equals(str1, str2, StringComparison.OrdinalIgnoreCase);
        }
        public static bool IsNullOrWhiteSpace(this string? str)
        {
            return string.IsNullOrWhiteSpace(str);
        }
    }
}
