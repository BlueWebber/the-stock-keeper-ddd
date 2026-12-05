using System.Net;
using System.Net.Http.Json;
using TheStockKeeper.Api.Tests.Support;

namespace TheStockKeeper.Api.Tests;

public sealed class ProductsApiTests(StockKeeperApi api) : IClassFixture<StockKeeperApi>
{
    private readonly HttpClient _client = api.Client;
    private readonly Shop _shop = new(api.Client);

    [Fact]
    public async Task A_product_added_with_stock_was_restocked_today_and_carries_a_version()
    {
        var product = await _shop.Product("Rice 1kg", sellPrice: 30.5m, quantity: 12);

        Assert.Equal(12, product.QuantityInStorage);
        Assert.Equal(30.5m, product.SellPrice);
        Assert.Equal(Shop.Today, product.LastRestock);
        Assert.NotEqual(0u, product.Version);
        Assert.Equal(product, await _shop.Find(product.Id));
    }

    [Fact]
    public async Task No_quantity_sent_means_none_in_storage_and_never_restocked()
    {
        var response = await _client.PostAsJsonAsync(
            "products",
            new { name = "Sugar 1kg", sellPrice = 25 }
        );

        var product = await Wire.Json(response, HttpStatusCode.Created);
        Assert.Equal(0, product.GetProperty("quantityInStorage").GetInt32());
        Assert.Equal(
            System.Text.Json.JsonValueKind.Null,
            product.GetProperty("lastRestock").ValueKind
        );
    }

    [Fact]
    public async Task A_missing_price_is_a_400_not_a_free_product()
    {
        var response = await _client.PostAsJsonAsync("products", new { name = "Tea" });

        Assert.Equal(
            ["sellPrice: request.required"],
            await Wire.Problem(response, HttpStatusCode.BadRequest)
        );
    }

    [Fact]
    public async Task Every_broken_rule_is_answered_under_its_field()
    {
        var yesterday = Shop.Today.AddDays(-1).ToString("yyyy-MM-dd");
        var response = await _client.PostAsJsonAsync(
            "products",
            new
            {
                name = "Tea",
                sellPrice = 1.005,
                quantityInStorage = -1,
                nextRestock = yesterday,
            }
        );

        Assert.Equal(
            ["sellPrice: money.fractionOfPiastre"],
            await Wire.Problem(response, HttpStatusCode.UnprocessableEntity)
        );

        // The value objects are parsed first; the product's own rules run once they're valid.
        response = await _client.PostAsJsonAsync(
            "products",
            new
            {
                name = "Tea",
                sellPrice = 10,
                quantityInStorage = -1,
                nextRestock = yesterday,
            }
        );
        Assert.Equal(
            ["nextRestock: nextRestock.inThePast", "quantityInStorage: quantityInStorage.negative"],
            await Wire.Problem(response, HttpStatusCode.UnprocessableEntity)
        );
    }
}
