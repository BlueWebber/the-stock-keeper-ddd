using System.Net;
using System.Net.Http.Json;
using TheStockKeeper.Api.Tests.Support;

namespace TheStockKeeper.Api.Tests;

// Issuing invoices end to end. Tests in a class run one at a time, and each reads the counters it relies on first, so
// they don't depend on each other's order.
public sealed class InvoicesApiTests(StockKeeperApi api) : IClassFixture<StockKeeperApi>
{
    private const string LastWinter = "2026-01-15T10:00:00"; // Cairo wall-clock time, no offset

    private readonly HttpClient _client = api.Client;
    private readonly Shop _shop = new(api.Client);

    [Fact]
    public async Task A_sale_takes_the_next_numbers_moves_stock_and_answers_in_cairo_time()
    {
        var customer = await _shop.Customer();
        var rice = await _shop.Product("Rice", sellPrice: 10.25m, quantity: 5);
        var lastIssued = await _shop.LastIssued();

        var response = await _shop.IssueSale(
            Sale(customer, lastIssued, Line(rice, quantity: 2, discount: 10.25m, taxRate: 0.14m))
        );

        var invoice = await Wire.Json(response, HttpStatusCode.Created);
        Assert.Equal(10.25m, invoice.GetProperty("net").GetDecimal());
        Assert.Equal(1.44m, invoice.GetProperty("tax").GetDecimal()); // 1.435, rounded away from zero
        Assert.Equal(11.69m, invoice.GetProperty("total").GetDecimal());
        Assert.Equal("Ali Hassan", invoice.GetProperty("counterpartyName").GetString());
        Assert.Equal(LastWinter, invoice.GetProperty("issueDate").GetString());
        Assert.Equal(lastIssued + 1, await _shop.LastIssued());
        Assert.Equal(3, (await _shop.Find(rice.Id)).QuantityInStorage);
    }

    [Fact]
    public async Task Sale_numbers_run_on_without_gaps()
    {
        var customer = await _shop.Customer();
        var tea = await _shop.Product("Tea");

        var first = await Wire.Json(
            await _shop.IssueSale(Sale(customer, await _shop.LastIssued(), Line(tea))),
            HttpStatusCode.Created
        );
        tea = await _shop.Find(tea.Id);
        var second = await Wire.Json(
            await _shop.IssueSale(Sale(customer, await _shop.LastIssued(), Line(tea))),
            HttpStatusCode.Created
        );

        Assert.Equal(
            first.GetProperty("sellNumber").GetInt32() + 1,
            second.GetProperty("sellNumber").GetInt32()
        );
    }

    [Fact]
    public async Task A_sale_may_oversell()
    {
        var customer = await _shop.Customer();
        var salt = await _shop.Product("Salt", quantity: 1);

        await Wire.Json(
            await _shop.IssueSale(
                Sale(customer, await _shop.LastIssued(), Line(salt, quantity: 3))
            ),
            HttpStatusCode.Created
        );

        Assert.Equal(-2, (await _shop.Find(salt.Id)).QuantityInStorage);
    }

    [Fact]
    public async Task A_purchase_adds_stock_and_marks_the_restock()
    {
        var supplier = await _shop.Supplier();
        var flour = await _shop.Product("Flour", quantity: 0);

        var response = await _shop.IssuePurchase(
            new
            {
                counterparty = supplier,
                issueDate = LastWinter,
                buyNumber = "DF-1001",
                lastIssued = await _shop.LastIssued(),
                lines = new[]
                {
                    new
                    {
                        product = flour.Id,
                        version = flour.Version,
                        quantity = 6,
                        unitPrice = 18.5m,
                        taxRate = 0.14m,
                    },
                },
            }
        );

        var invoice = await Wire.Json(response, HttpStatusCode.Created);
        Assert.Equal("DF-1001", invoice.GetProperty("buyNumber").GetString());
        Assert.Equal(
            System.Text.Json.JsonValueKind.Null,
            invoice.GetProperty("sellNumber").ValueKind
        );
        var restocked = await _shop.Find(flour.Id);
        Assert.Equal(6, restocked.QuantityInStorage);
        Assert.Equal(Shop.Today, restocked.LastRestock);
    }

    [Fact]
    public async Task Sending_the_same_draft_twice_issues_it_once()
    {
        var customer = await _shop.Customer();
        var oil = await _shop.Product("Oil");
        var lastIssued = await _shop.LastIssued();
        var draft = Sale(customer, lastIssued, Line(oil));

        await Wire.Json(await _shop.IssueSale(draft), HttpStatusCode.Created);
        var second = await _shop.IssueSale(draft);

        Assert.Equal(
            [$"(general): invoice.staleDraft {{ lastIssued = {lastIssued + 1} }}"],
            await Wire.Problem(second, HttpStatusCode.Conflict)
        );
        Assert.Equal(9, (await _shop.Find(oil.Id)).QuantityInStorage); // moved once
    }

    [Fact]
    public async Task A_draft_that_saw_an_older_product_is_refused_and_nothing_is_kept()
    {
        var customer = await _shop.Customer();
        var beans = await _shop.Product("Beans");
        var draftSaw = beans; // the version the draft was opened with

        // Someone else sells beans first: the product's stock, and so its version, change.
        await Wire.Json(
            await _shop.IssueSale(Sale(customer, await _shop.LastIssued(), Line(beans))),
            HttpStatusCode.Created
        );
        var lastIssued = await _shop.LastIssued();

        var stale = await _shop.IssueSale(Sale(customer, lastIssued, Line(draftSaw)));

        Assert.Equal(
            ["(general): invoice.staleProducts"],
            await Wire.Problem(stale, HttpStatusCode.Conflict)
        );
        Assert.Equal(lastIssued, await _shop.LastIssued()); // the number taken under the lock was rolled back
        Assert.Equal(9, (await _shop.Find(beans.Id)).QuantityInStorage);
    }

    [Fact]
    public async Task Selling_to_a_supplier_is_refused_at_the_counterparty()
    {
        var supplier = await _shop.Supplier();
        var milk = await _shop.Product("Milk");

        var response = await _shop.IssueSale(Sale(supplier, await _shop.LastIssued(), Line(milk)));

        Assert.Equal(
            ["counterparty: counterparty.sellingToSupplier"],
            await Wire.Problem(response, HttpStatusCode.UnprocessableEntity)
        );
    }

    [Fact]
    public async Task An_unknown_counterparty_is_a_404_at_its_field()
    {
        var milk = await _shop.Product("Milk");

        var response = await _shop.IssueSale(
            Sale(Guid.NewGuid(), await _shop.LastIssued(), Line(milk))
        );

        Assert.Equal(
            ["counterparty: person.notFound"],
            await Wire.Problem(response, HttpStatusCode.NotFound)
        );
    }

    [Fact]
    public async Task Line_errors_are_placed_by_line_number_counting_from_one()
    {
        var customer = await _shop.Customer();
        var rice = await _shop.Product("Rice");
        var sugar = await _shop.Product("Sugar");

        var response = await _shop.IssueSale(
            Sale(
                customer,
                await _shop.LastIssued(),
                Line(rice),
                Line(sugar, quantity: 0, taxRate: 2m),
                Line(rice)
            )
        );

        Assert.Equal(
            [
                "lines.2.quantity: quantity.notPositive",
                "lines.2.taxRate: taxRate.outOfRange { max = 1, min = 0 }",
            ],
            await Wire.Problem(response, HttpStatusCode.UnprocessableEntity)
        );
    }

    [Fact]
    public async Task A_repeated_product_names_the_line_that_has_it_first()
    {
        var customer = await _shop.Customer();
        var rice = await _shop.Product("Rice");
        var sugar = await _shop.Product("Sugar");

        var response = await _shop.IssueSale(
            Sale(customer, await _shop.LastIssued(), Line(rice), Line(sugar), Line(rice))
        );

        Assert.Equal(
            ["lines.3.product: product.duplicate { firstLine = 1 }"],
            await Wire.Problem(response, HttpStatusCode.UnprocessableEntity)
        );
    }

    [Fact]
    public async Task An_unknown_product_is_a_404_on_its_line()
    {
        var customer = await _shop.Customer();
        var rice = await _shop.Product("Rice");
        var ghost = rice with { Id = Guid.NewGuid() };

        var response = await _shop.IssueSale(
            Sale(customer, await _shop.LastIssued(), Line(rice), Line(ghost))
        );

        Assert.Equal(
            ["lines.2.product: product.notFound"],
            await Wire.Problem(response, HttpStatusCode.NotFound)
        );
    }

    [Fact]
    public async Task An_invoice_without_lines_is_refused_as_a_whole()
    {
        var customer = await _shop.Customer();

        var response = await _shop.IssueSale(Sale(customer, await _shop.LastIssued()));

        Assert.Equal(
            ["(general): invoice.noLines"],
            await Wire.Problem(response, HttpStatusCode.UnprocessableEntity)
        );
    }

    [Theory]
    [InlineData("2026-01-15T10:00:00Z")]
    [InlineData("2026-01-15T10:00:00+02:00")]
    public async Task An_issue_date_with_an_offset_is_refused(string issueDate)
    {
        var customer = await _shop.Customer();
        var rice = await _shop.Product("Rice");

        var response = await _shop.IssueSale(
            Sale(customer, await _shop.LastIssued(), Line(rice)) with
            {
                IssueDate = issueDate,
            }
        );

        Assert.Equal(
            ["issueDate: request.offsetNotAllowed"],
            await Wire.Problem(response, HttpStatusCode.BadRequest)
        );
    }

    [Fact]
    public async Task A_time_skipped_by_the_spring_clock_change_is_refused()
    {
        // Cairo's clocks went from 00:00 to 01:00 on 24 April 2026: 00:30 never happened there.
        var customer = await _shop.Customer();
        var rice = await _shop.Product("Rice");

        var response = await _shop.IssueSale(
            Sale(customer, await _shop.LastIssued(), Line(rice)) with
            {
                IssueDate = "2026-04-24T00:30:00",
            }
        );

        Assert.Equal(
            ["issueDate: issueDate.skippedByClockChange"],
            await Wire.Problem(response, HttpStatusCode.UnprocessableEntity)
        );
    }

    [Fact]
    public async Task An_issue_date_in_the_future_is_refused()
    {
        var customer = await _shop.Customer();
        var rice = await _shop.Product("Rice");

        var response = await _shop.IssueSale(
            Sale(customer, await _shop.LastIssued(), Line(rice)) with
            {
                IssueDate = Shop.CairoNowPlus(TimeSpan.FromHours(1)),
            }
        );

        Assert.Equal(
            ["issueDate: issueDate.inTheFuture"],
            await Wire.Problem(response, HttpStatusCode.UnprocessableEntity)
        );
    }

    [Fact]
    public async Task A_field_the_form_does_not_have_is_refused_not_ignored()
    {
        // A sale line takes the product's price; a unit price sent anyway is a client bug.
        var customer = await _shop.Customer();
        var rice = await _shop.Product("Rice");

        var response = await _shop.IssueSale(
            new
            {
                counterparty = customer,
                issueDate = LastWinter,
                lastIssued = await _shop.LastIssued(),
                lines = new[]
                {
                    new
                    {
                        product = rice.Id,
                        version = rice.Version,
                        quantity = 1,
                        taxRate = 0.14m,
                        unitPrice = 1m,
                    },
                },
            }
        );

        Assert.Contains(await Wire.Problem(response, HttpStatusCode.BadRequest), issue =>
            issue.EndsWith("request.malformed", StringComparison.Ordinal)
        );
    }

    private static SaleRequest Sale(Guid counterparty, int lastIssued, params SaleLine[] lines) =>
        new(counterparty, LastWinter, lastIssued, lines);

    private static SaleLine Line(
        ProductRow product,
        int quantity = 1,
        decimal discount = 0m,
        decimal taxRate = 0.14m
    ) => new(product.Id, product.Version, quantity, discount, taxRate);

    // The request bodies, spelled as the client sends them (camelCase on the wire).
    private sealed record SaleRequest(
        Guid Counterparty,
        string IssueDate,
        int LastIssued,
        SaleLine[] Lines
    );

    private sealed record SaleLine(
        Guid Product,
        uint Version,
        int Quantity,
        decimal Discount,
        decimal TaxRate
    );
}
