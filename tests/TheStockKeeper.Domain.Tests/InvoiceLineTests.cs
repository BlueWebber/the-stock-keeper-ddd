using TheStockKeeper.Domain.Invoices;
using TheStockKeeper.Domain.Tests.Support;
using static TheStockKeeper.Domain.Tests.Support.Outcome;

namespace TheStockKeeper.Domain.Tests;

public sealed class InvoiceLineTests
{
    private static readonly InvoiceId Invoice = InvoiceId.New();

    [Fact]
    public void A_sale_line_sells_at_the_products_current_price()
    {
        var line = Value(Sale(Make.Product(sellPrice: 12.50m), quantity: 3, taxRate: 0m));

        Assert.Equal(12.50m, line.UnitPrice.Amount);
        Assert.Equal(37.50m, line.Gross.Amount);
    }

    [Fact]
    public void A_purchase_line_buys_at_the_suppliers_price()
    {
        var line = Make.PurchaseLine(
            Invoice,
            1,
            Make.Product(sellPrice: 30m),
            unitPrice: 21.75m,
            quantity: 2
        );

        Assert.Equal(21.75m, line.UnitPrice.Amount);
        Assert.Equal(43.50m, line.Gross.Amount);
    }

    [Fact]
    public void Net_is_gross_less_the_discount_and_tax_is_rounded_per_line()
    {
        // 10.25 × 2 = 20.50 gross; less 10.25 = 10.25 net; × 14% = 1.435, rounded away from zero to 1.44.
        var line = Value(
            Sale(Make.Product(sellPrice: 10.25m), quantity: 2, discount: 10.25m, taxRate: 0.14m)
        );

        Assert.Equal(20.50m, line.Gross.Amount);
        Assert.Equal(10.25m, line.Net.Amount);
        Assert.Equal(1.44m, line.Tax.Amount);
        Assert.Equal(11.69m, line.Total.Amount);
    }

    [Fact]
    public void A_discount_larger_than_the_line_brings_it_to_zero_not_below()
    {
        var line = Value(Sale(Make.Product(sellPrice: 5m), quantity: 1, discount: 8m));

        Assert.Equal(0m, line.Net.Amount);
        Assert.Equal(0m, line.Tax.Amount);
        Assert.Equal(0m, line.Total.Amount);
        Assert.Equal(8m, line.Discount.Amount); // stored as entered
    }

    [Fact]
    public void Every_broken_rule_is_reported_together() =>
        Assert.Equal(
            ["Quantity: quantity.notPositive", "TaxRate: taxRate.outOfRange { max = 1, min = 0 }"],
            Issues(Sale(Make.Product(), quantity: 0, taxRate: 1.5m))
        );

    [Theory]
    [InlineData("0")]
    [InlineData("1")]
    public void Tax_rates_from_zero_to_one_hundred_percent_are_allowed(string rate) =>
        Value(Sale(Make.Product(), taxRate: decimal.Parse(rate)));

    [Fact]
    public void A_line_remembers_the_products_name_as_it_was() =>
        Assert.Equal("Rice 1kg", Value(Sale(Make.Product("Rice 1kg"))).Snapshot.ProductName);

    [Fact]
    public void Numbering_lines_from_zero_is_the_callers_bug_and_throws() =>
        Assert.Throws<ArgumentException>(() => Sale(Make.Product(), lineNumber: 0));

    private static Common.Results.Result<InvoiceLine> Sale(
        Products.Product product,
        int quantity = 1,
        decimal discount = 0m,
        decimal taxRate = 0.14m,
        int lineNumber = 1
    ) =>
        InvoiceLine.CreateSale(
            Invoice,
            lineNumber,
            quantity,
            Make.Money(discount),
            taxRate,
            product
        );
}
