using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using TireCo.Core.Dtos;

namespace TireCo.Tests;

// Small helpers so each test reads as: call the API, check the rule.
public static class TestApi
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public static Task<HttpResponseMessage> PostJson<T>(this HttpClient c, string url, T body) => c.PostAsJsonAsync(url, body, Json);
    public static Task<HttpResponseMessage> PutJson<T>(this HttpClient c, string url, T body) => c.PutAsJsonAsync(url, body, Json);

    public static async Task<T> Read<T>(this HttpResponseMessage r)
    {
        Assert.True(r.IsSuccessStatusCode, $"{(int)r.StatusCode}: {await r.Content.ReadAsStringAsync()}");
        return (await r.Content.ReadFromJsonAsync<T>(Json))!;
    }

    public static async Task<T> Read<T>(this Task<HttpResponseMessage> r) => await (await r).Read<T>();

    public static async Task<T> GetJson<T>(this HttpClient c, string url) => await (await c.GetAsync(url)).Read<T>();

    // Field names named in a validation problem's "errors", lower-cased.
    public static async Task<string[]> ErrorFields(this HttpResponseMessage r) =>
        (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").EnumerateObject()
            .Select(p => p.Name.ToLowerInvariant()).ToArray();

    // A product in a fresh category, created by a Manager client, so tests never share rows.
    public static async Task<ProductDetail> NewProduct(this HttpClient manager, int quantity = 10, decimal price = 10m, int? minimum = 5)
    {
        var category = await (await manager.PostJson("/api/categories", new CategoryRequest("Cat-" + Guid.NewGuid().ToString("N")))).Read<CategoryDto>();
        return await (await manager.PostJson("/api/products", new CreateProductRequest(
            "P" + Guid.NewGuid().ToString("N")[..12], "Part " + Guid.NewGuid().ToString("N")[..8], category.CategoryId, 1, price, quantity, minimum, null))).Read<ProductDetail>();
    }

    public static Task<HttpResponseMessage> StockOut(this HttpClient c, int productId, int quantity, int? jobId = null) =>
        jobId is null
            ? c.PostJson("/api/stock-movements/stock-out", new StockOutRequest(productId, quantity, "Damaged"))
            : c.PostJson($"/api/jobs/{jobId}/parts", new IssuePartRequest(productId, quantity));
}
