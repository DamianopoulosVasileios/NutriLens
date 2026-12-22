using System.Text.Json.Serialization;

namespace NutriLens.FoodCatalog.Infrastructure.Integrations.MatvaretabellenDtos
{
    // nutrients.json
    public sealed record NutrientsResponse(
        [property: JsonPropertyName("nutrients")] List<NutrientDto> Nutrients,
        [property: JsonPropertyName("locale")] string Locale);

    public sealed record NutrientDto(
        [property: JsonPropertyName("nutrientId")] string NutrientId,
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("unit")] string Unit,
        [property: JsonPropertyName("euroFirId")] string EuroFirId,
        [property: JsonPropertyName("euroFirName")] string EuroFirName,
        [property: JsonPropertyName("decimalPrecision")] int DecimalPrecision,
        [property: JsonPropertyName("uri")] string Uri,
        [property: JsonPropertyName("parentId")] string? ParentId = null);

    // foods.json
    public sealed record FoodsResponse(
        [property: JsonPropertyName("foods")] List<FoodDto> Foods,
        [property: JsonPropertyName("locale")] string Locale);

    public sealed record FoodDto(
        [property: JsonPropertyName("foodId")] string FoodId,
        [property: JsonPropertyName("foodName")] string FoodName,
        [property: JsonPropertyName("latinName")] string LatinName,
        [property: JsonPropertyName("foodGroupId")] string FoodGroupId,
        [property: JsonPropertyName("uri")] string Uri,
        [property: JsonPropertyName("searchKeywords")] List<string> SearchKeywords,
        [property: JsonPropertyName("langualCodes")] List<string> LangualCodes,
        [property: JsonPropertyName("calories")] MeasurementDto Calories,
        [property: JsonPropertyName("energy")] MeasurementDto Energy,
        [property: JsonPropertyName("ediblePart")] EdiblePartDto EdiblePart,
        [property: JsonPropertyName("portions")] List<PortionDto> Portions,
        [property: JsonPropertyName("constituents")] List<ConstituentDto> Constituents);

    public sealed record MeasurementDto(
        [property: JsonPropertyName("quantity")] decimal? Quantity = null,
        [property: JsonPropertyName("unit")] string? Unit = null,
        [property: JsonPropertyName("sourceId")] string? SourceId = null);

    public sealed record EdiblePartDto(
        [property: JsonPropertyName("percent")] int? Percent = null,
        [property: JsonPropertyName("sourceId")] string? SourceId = null);

    public sealed record PortionDto(
        [property: JsonPropertyName("id")] string Id,
        [property: JsonPropertyName("portionName")] string PortionName,
        [property: JsonPropertyName("portionUnit")] string PortionUnit,
        [property: JsonPropertyName("quantity")] decimal Quantity,
        [property: JsonPropertyName("unit")] string Unit);

    public sealed record ConstituentDto(
        [property: JsonPropertyName("nutrientId")] string NutrientId,
        [property: JsonPropertyName("quantity")] decimal? Quantity = null,
        [property: JsonPropertyName("unit")] string? Unit = null,
        [property: JsonPropertyName("sourceId")] string? SourceId = null);

    public sealed record FoodGroupsResponse(
        [property: JsonPropertyName("foodGroups")] List<FoodGroupDto> FoodGroups,
        [property: JsonPropertyName("locale")] string Locale);

    public sealed record FoodGroupDto(
        [property: JsonPropertyName("foodGroupId")] string FoodGroupId,
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("parentId")] string? ParentId = null);

    public sealed record LangualResponse(
        [property: JsonPropertyName("codes")] List<LangualCodeDto> Codes);

    public sealed record LangualCodeDto(
        [property: JsonPropertyName("langualCode")] string LangualCode,
        [property: JsonPropertyName("description")] string Description);

    public sealed record SourcesResponse(
        [property: JsonPropertyName("sources")] List<SourceDto> Sources,
        [property: JsonPropertyName("locale")] string Locale);

    public sealed record SourceDto(
        [property: JsonPropertyName("sourceId")] string SourceId,
        [property: JsonPropertyName("description")] string Description);
}
