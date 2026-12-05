using TheStockKeeper.Domain.Invoices;
using TheStockKeeper.Domain.People;
using TheStockKeeper.Domain.Tests.Support;
using static TheStockKeeper.Domain.Tests.Support.Outcome;

namespace TheStockKeeper.Domain.Tests;

public sealed class InvoiceTests
{
    private static readonly SupplierBuyNumber BuyNumber = Value(
        SupplierBuyNumber.Create("INV-0042")
    );

    [Fact]
    public void A_sale_totals_its_lines_and_keeps_the_customer_as_they_were()
    {
        var id = InvoiceId.New();
        var customer = Make.Customer("Ali Hassan");
        var lines = new[]
        {
            Make.SaleLine(
                id,
                1,
                Make.Product("Rice", sellPrice: 10.25m),
                quantity: 2,
                discount: 10.25m
            ),
            Make.SaleLine(id, 2, Make.Product("Sugar", sellPrice: 20m), quantity: 1),
        };

        var invoice = Value(Invoice.CreateSale(id, 7, Make.Now, Make.Now, lines, customer));

        Assert.Equal(7, invoice.SellNumber);
        Assert.Null(invoice.BuyNumber);
        Assert.Equal(30.25m, invoice.Net.Amount); // 10.25 + 20.00
        Assert.Equal(4.24m, invoice.Tax.Amount); // 1.44 + 2.80, each line rounded on its own
        Assert.Equal(34.49m, invoice.Total.Amount);
        Assert.Equal(customer.Id, invoice.CounterpartyId);
        Assert.Equal("Ali Hassan", invoice.Snapshot.CounterpartyName);
        Assert.Equal("someone@example.com", invoice.Snapshot.CounterpartyEmail);
        Assert.Equal("01012345678", invoice.Snapshot.CounterpartyPhone);
    }

    [Fact]
    public void A_purchase_carries_the_suppliers_number_and_no_sale_number()
    {
        var id = InvoiceId.New();

        var invoice = Value(
            Invoice.CreatePurchase(
                id,
                BuyNumber,
                Make.Now,
                Make.Now,
                [Purchase(id, 1)],
                Make.Supplier()
            )
        );

        Assert.Null(invoice.SellNumber);
        Assert.Equal("INV-0042", invoice.BuyNumber?.Value);
    }

    [Fact]
    public void Lines_are_kept_in_line_number_order()
    {
        var id = InvoiceId.New();
        var first = Sale(id, 1);
        var second = Sale(id, 2);

        var invoice = Value(
            Invoice.CreateSale(id, 1, Make.Now, Make.Now, [second, first], Make.Customer())
        );

        Assert.Equal([1, 2], invoice.Lines.Select(line => line.LineNumber));
    }

    [Fact]
    public void An_invoice_needs_a_line_and_says_so_alone() =>
        Assert.Equal(
            ["(root): invoice.noLines"],
            Issues(
                Invoice.CreateSale(
                    InvoiceId.New(),
                    1,
                    Make.Now.AddDays(1),
                    Make.Now,
                    [],
                    Make.Supplier()
                )
            )
        );

    [Fact]
    public void A_sale_goes_to_a_customer()
    {
        var id = InvoiceId.New();

        Assert.Equal(
            ["Counterparty: counterparty.sellingToSupplier"],
            Issues(Invoice.CreateSale(id, 1, Make.Now, Make.Now, [Sale(id, 1)], Make.Supplier()))
        );
    }

    [Fact]
    public void A_purchase_comes_from_a_supplier()
    {
        var id = InvoiceId.New();

        Assert.Equal(
            ["Counterparty: counterparty.buyingFromCustomer"],
            Issues(
                Invoice.CreatePurchase(
                    id,
                    BuyNumber,
                    Make.Now,
                    Make.Now,
                    [Purchase(id, 1)],
                    Make.Customer()
                )
            )
        );
    }

    [Fact]
    public void An_issue_date_up_to_five_minutes_ahead_is_clock_skew_and_allowed()
    {
        var id = InvoiceId.New();
        var issued = Make.Now.AddMinutes(Invoice.AllowedClockSkewMinutes);

        Value(Invoice.CreateSale(id, 1, issued, Make.Now, [Sale(id, 1)], Make.Customer()));
    }

    [Fact]
    public void An_issue_date_further_ahead_is_refused()
    {
        var id = InvoiceId.New();
        var issued = Make.Now.AddMinutes(Invoice.AllowedClockSkewMinutes).AddSeconds(1);

        Assert.Equal(
            ["IssueDate: issueDate.inTheFuture"],
            Issues(Invoice.CreateSale(id, 1, issued, Make.Now, [Sale(id, 1)], Make.Customer()))
        );
    }

    [Fact]
    public void Each_repeat_of_a_product_is_reported_on_its_own_line_naming_the_first()
    {
        var id = InvoiceId.New();
        var rice = Make.Product("Rice");
        var lines = new[]
        {
            Make.SaleLine(id, 1, rice),
            Make.SaleLine(id, 2, Make.Product("Sugar")),
            Make.SaleLine(id, 3, rice),
            Make.SaleLine(id, 4, rice),
        };

        Assert.Equal(
            [
                "Lines.3.Product: product.duplicate { firstLine = 1 }",
                "Lines.4.Product: product.duplicate { firstLine = 1 }",
            ],
            Issues(Invoice.CreateSale(id, 1, Make.Now, Make.Now, lines, Make.Customer()))
        );
    }

    [Fact]
    public void Every_broken_rule_is_reported_together()
    {
        var id = InvoiceId.New();
        var rice = Make.Product("Rice");

        Assert.Equal(
            [
                "Counterparty: counterparty.sellingToSupplier",
                "IssueDate: issueDate.inTheFuture",
                "Lines.2.Product: product.duplicate { firstLine = 1 }",
            ],
            Issues(
                Invoice.CreateSale(
                    id,
                    1,
                    Make.Now.AddDays(1),
                    Make.Now,
                    [Make.SaleLine(id, 1, rice), Make.SaleLine(id, 2, rice)],
                    Make.Supplier()
                )
            )
        );
    }

    [Fact]
    public void A_gap_in_the_line_numbers_is_the_callers_bug_and_throws()
    {
        var id = InvoiceId.New();

        Assert.Throws<ArgumentException>(() =>
            Invoice.CreateSale(
                id,
                1,
                Make.Now,
                Make.Now,
                [Sale(id, 1), Sale(id, 3)],
                Make.Customer()
            )
        );
    }

    [Fact]
    public void A_line_of_another_invoice_is_the_callers_bug_and_throws()
    {
        var id = InvoiceId.New();

        Assert.Throws<ArgumentException>(() =>
            Invoice.CreateSale(
                id,
                1,
                Make.Now,
                Make.Now,
                [Sale(InvoiceId.New(), 1)],
                Make.Customer()
            )
        );
    }

    private static InvoiceLine Sale(InvoiceId id, int lineNumber) =>
        Make.SaleLine(id, lineNumber, Make.Product($"Product {lineNumber}"));

    private static InvoiceLine Purchase(InvoiceId id, int lineNumber) =>
        Make.PurchaseLine(id, lineNumber, Make.Product($"Product {lineNumber}"));
}
