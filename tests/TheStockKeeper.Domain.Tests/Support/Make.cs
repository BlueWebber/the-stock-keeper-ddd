using TheStockKeeper.Domain.Common;
using TheStockKeeper.Domain.Invoices;
using TheStockKeeper.Domain.People;
using TheStockKeeper.Domain.Products;

namespace TheStockKeeper.Domain.Tests.Support;

// Valid domain objects for tests that are about something else. Each builder takes only what tests vary.
internal static class Make
{
    public static readonly DateOnly Today = new(2026, 3, 10);
    public static readonly DateTime Now = new(2026, 3, 10, 9, 0, 0, DateTimeKind.Utc);

    public static Money Money(decimal amount) => Common.Money.Of(amount).Unwrap();

    public static Person Customer(string name = "Ali Hassan") => Person(name, PersonRole.Customer);

    public static Person Supplier(string name = "Delta Foods") => Person(name, PersonRole.Supplier);

    public static Product Product(
        string name = "Rice 1kg",
        decimal sellPrice = 30m,
        int quantity = 10
    ) =>
        Products
            .Product.Create(
                ProductName.Create(name).Unwrap(),
                quantity,
                Money(sellPrice),
                note: null,
                Today,
                nextRestock: null
            )
            .Unwrap();

    public static InvoiceLine SaleLine(
        InvoiceId invoice,
        int lineNumber,
        Product product,
        int quantity = 1,
        decimal discount = 0m,
        decimal taxRate = 0.14m
    ) =>
        InvoiceLine
            .CreateSale(invoice, lineNumber, quantity, Money(discount), taxRate, product)
            .Unwrap();

    public static InvoiceLine PurchaseLine(
        InvoiceId invoice,
        int lineNumber,
        Product product,
        decimal unitPrice = 20m,
        int quantity = 1
    ) =>
        InvoiceLine
            .CreatePurchase(
                invoice,
                lineNumber,
                quantity,
                Money(unitPrice),
                Money(0m),
                0.14m,
                product
            )
            .Unwrap();

    private static Person Person(string name, PersonRole role) =>
        People
            .Person.Register(
                PersonName.Create(name).Unwrap(),
                PersonEmail.Create("someone@example.com").Unwrap(),
                PersonPhone.From("010 1234 5678").Unwrap(),
                note: null,
                role
            )
            .Unwrap();
}
