using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace TheStockKeeper.Api.Tests.Support;

// Test data, made through the API itself (no SQL), so every row is one the app could have made.
internal sealed class Shop(HttpClient client)
{
    // Cairo's date and wall-clock time, as the server reads them for "today" and "now".
    public static readonly TimeZoneInfo Cairo = TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");

    public static DateOnly Today =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, Cairo).DateTime);

    public static string CairoNowPlus(TimeSpan offset) =>
        TimeZoneInfo
            .ConvertTime(DateTimeOffset.UtcNow + offset, Cairo)
            .DateTime.ToString("yyyy-MM-ddTHH:mm:ss");

    public Task<Guid> Customer(string name = "Ali Hassan") => Person(name, "Customer");

    public Task<Guid> Supplier(string name = "Delta Foods") => Person(name, "Supplier");

    public async Task<ProductRow> Product(string name, decimal sellPrice = 30m, int quantity = 10)
    {
        var response = await client.PostAsJsonAsync(
            "products",
            new
            {
                name,
                sellPrice,
                quantityInStorage = quantity,
            }
        );
        return (await Wire.Json(response, HttpStatusCode.Created)).Deserialize<ProductRow>(Web)!;
    }

    // The product as the product list shows it now (its stock and version change with every invoice).
    public async Task<ProductRow> Find(Guid product)
    {
        for (var page = 1; ; page++)
        {
            var rows = await client.GetFromJsonAsync<List<ProductRow>>($"products?page={page}");
            if (rows is null or { Count: 0 })
            {
                throw new InvalidOperationException(
                    $"Product {product} isn't in the product list."
                );
            }

            if (rows.FirstOrDefault(row => row.Id == product) is { } found)
            {
                return found;
            }
        }
    }

    public async Task<int> LastIssued() =>
        (await client.GetFromJsonAsync<LastIssuedRow>("invoices/last-issued"))!.LastIssued;

    public Task<HttpResponseMessage> IssueSale(object request) =>
        client.PostAsJsonAsync("invoices/sales", request);

    public Task<HttpResponseMessage> IssuePurchase(object request) =>
        client.PostAsJsonAsync("invoices/purchases", request);

    private async Task<Guid> Person(string name, string role)
    {
        var response = await client.PostAsJsonAsync(
            "people",
            new
            {
                name,
                phone = "010 1234 5678",
                role,
            }
        );
        return (await Wire.Json(response, HttpStatusCode.Created)).GetProperty("id").GetGuid();
    }

    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);
}

public sealed record ProductRow(
    Guid Id,
    string Name,
    int QuantityInStorage,
    decimal SellPrice,
    DateOnly? LastRestock,
    uint Version
);

public sealed record LastIssuedRow(int LastIssued);
