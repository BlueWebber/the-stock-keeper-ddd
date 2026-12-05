using System.Net;
using System.Text.Json;
using TheStockKeeper.Api.Tests.Support;

namespace TheStockKeeper.Api.Tests;

// Requests at the same time, on one product. What these prove: the counter rows are taken under a lock
// (UPDATE … RETURNING inside the transaction), the draft's lastIssued is checked under that lock, and each product's
// version is checked atomically at save. Without any one of them, a run here produces a duplicate or skipped number,
// two invoices from one draft, or stock that doesn't add up.
public sealed class ConcurrencyApiTests(StockKeeperApi api) : IClassFixture<StockKeeperApi>
{
    private const int Clerks = 20;

    private readonly Shop _shop = new(api.Client);

    [Fact]
    public async Task The_same_draft_sent_by_many_at_once_is_issued_exactly_once()
    {
        var customer = await _shop.Customer();
        var product = await _shop.Product("Rice", quantity: 100);
        var lastIssued = await _shop.LastIssued();
        var draft = Sale(customer, lastIssued, product);

        var responses = await Task.WhenAll(
            Enumerable.Range(0, Clerks).Select(_ => _shop.IssueSale(draft))
        );

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        // The losers are refused as the same draft sent again (the lastIssued check, under the counter lock), not
        // just as a draft whose product moved on: the product version alone would also refuse them, so the code is
        // what shows which check answered.
        foreach (
            var refused in responses.Where(response =>
                response.StatusCode != HttpStatusCode.Created
            )
        )
        {
            Assert.Equal(
                [$"(general): invoice.staleDraft {{ lastIssued = {lastIssued + 1} }}"],
                await Wire.Problem(refused, HttpStatusCode.Conflict)
            );
        }

        Assert.Equal(lastIssued + 1, await _shop.LastIssued());
        Assert.Equal(99, (await _shop.Find(product.Id)).QuantityInStorage);
    }

    [Fact]
    public async Task Clerks_selling_at_once_get_consecutive_numbers_and_the_stock_adds_up()
    {
        var customer = await _shop.Customer();
        var product = await _shop.Product("Sugar", quantity: 100);
        var lastIssuedBefore = await _shop.LastIssued();

        // Each clerk does what the client does on a 409: refresh the draft (the last issued number and the product's
        // version) and send it again.
        var numbers = await Task.WhenAll(
            Enumerable.Range(0, Clerks).Select(_ => SellOne(customer, product.Id))
        );

        var first = numbers.Min();
        Assert.Equal(Enumerable.Range(first, Clerks), numbers.Order()); // no gaps, no duplicates
        Assert.Equal(lastIssuedBefore + Clerks, await _shop.LastIssued());
        Assert.Equal(100 - Clerks, (await _shop.Find(product.Id)).QuantityInStorage);
    }

    private async Task<int> SellOne(Guid customer, Guid productId)
    {
        for (var attempt = 1; attempt <= 200; attempt++)
        {
            var product = await _shop.Find(productId);
            var response = await _shop.IssueSale(Sale(customer, await _shop.LastIssued(), product));

            if (response.StatusCode == HttpStatusCode.Created)
            {
                var invoice = await Wire.Json(response, HttpStatusCode.Created);
                return invoice.GetProperty("sellNumber").GetInt32();
            }

            // A conflict is the expected answer while others are ahead in the queue; anything else is a bug.
            var codes = await Wire.Problem(response, HttpStatusCode.Conflict);
            Assert.All(codes, code =>
                Assert.True(
                    code.StartsWith("(general): invoice.staleDraft", StringComparison.Ordinal)
                        || code == "(general): invoice.staleProducts",
                    code
                )
            );
        }

        throw new InvalidOperationException("A clerk couldn't issue a sale in 200 attempts.");
    }

    private static object Sale(Guid customer, int lastIssued, ProductRow product) =>
        new
        {
            counterparty = customer,
            issueDate = "2026-01-15T10:00:00",
            lastIssued,
            lines = new[]
            {
                new
                {
                    product = product.Id,
                    version = product.Version,
                    quantity = 1,
                    taxRate = 0.14m,
                },
            },
        };
}
