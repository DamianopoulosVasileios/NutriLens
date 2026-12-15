namespace NutriLens.FoodCatalog.Infrastructure.Persistence.Configurations
{
    internal static class ConfigurationHelpers
    {
        internal static string GetAllowedEnumValues<TEnum>(TEnum excludedValue) where TEnum : struct, Enum
        {
            return string.Join(", ", Enum.GetValues<TEnum>()
                .Where(x => !EqualityComparer<TEnum>.Default.Equals(x, excludedValue))
                .Select(x => $"'{x}'"));
        }
    }
}
