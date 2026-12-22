using NutriLens.FoodCatalog.Infrastructure.Integrations.MatvaretabellenDtos;

namespace NutriLens.FoodCatalog.Infrastructure.Integrations.Matvaretabellen
{
    public sealed class FoodDataProviderClient(HttpClient httpClient)
    {
        public Task<NutrientsResponse> GetNutrientsAsync(CancellationToken ct) =>
            GetAsync<NutrientsResponse>("en/nutrients.json", ct);

        public Task<FoodsResponse> GetFoodsAsync(CancellationToken ct) =>
            GetAsync<FoodsResponse>("en/foods.json", ct);

        public Task<FoodGroupsResponse> GetFoodGroupsAsync(CancellationToken ct) =>
            GetAsync<FoodGroupsResponse>("en/food-groups.json", ct);

        public Task<SourcesResponse> GetSourcesAsync(CancellationToken ct) =>
            GetAsync<SourcesResponse>("en/sources.json", ct);

        public Task<LangualResponse> GetLangualAsync(CancellationToken ct) =>
            GetAsync<LangualResponse>("langual.json", ct);


        private async Task<TResponse> GetAsync<TResponse>(string path, CancellationToken ct) where TResponse : class
        {
            return await httpClient.GetFromJsonAsync<TResponse>(path, ct)
                ?? throw new InvalidDataException($" returned a null JSON response for '{path}'.");
        }
    }
}