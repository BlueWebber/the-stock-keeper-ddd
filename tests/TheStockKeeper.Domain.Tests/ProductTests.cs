using TheStockKeeper.Domain.Products;
using TheStockKeeper.Domain.Tests.Support;
using static TheStockKeeper.Domain.Tests.Support.Outcome;

namespace TheStockKeeper.Domain.Tests;

public sealed class ProductTests
{
    private static readonly ProductName Rice = Value(ProductName.Create("Rice 1kg"));

    [Fact]
    public void A_product_added_with_stock_was_restocked_today() =>
        Assert.Equal(Make.Today, Value(Create(quantity: 5)).LastRestock);

    [Fact]
    public void A_product_added_with_none_has_never_been_restocked() =>
        Assert.Null(Value(Create(quantity: 0)).LastRestock);

    [Fact]
    public void A_next_restock_today_is_allowed() =>
        Assert.Equal(Make.Today, Value(Create(nextRestock: Make.Today)).NextRestock);

    [Fact]
    public void Every_broken_rule_is_reported_under_its_own_field() =>
        Assert.Equal(
            ["NextRestock: nextRestock.inThePast", "QuantityInStorage: quantityInStorage.negative"],
            Issues(Create(quantity: -1, nextRestock: Make.Today.AddDays(-1)))
        );

    [Fact]
    public void A_sale_may_take_stock_below_zero()
    {
        var product = Value(Create(quantity: 2));

        Succeeded(product.RecordSale(5));

        Assert.Equal(-3, product.QuantityInStorage);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void A_movement_moves_at_least_one_unit(int quantity)
    {
        var product = Value(Create(quantity: 2));

        Assert.Equal(["Quantity: quantity.notPositive"], Issues(product.RecordSale(quantity)));
        Assert.Equal(
            ["Quantity: quantity.notPositive"],
            Issues(product.RecordPurchase(quantity, Make.Today))
        );
        Assert.Equal(2, product.QuantityInStorage);
    }

    [Fact]
    public void A_purchase_adds_stock_and_marks_the_restock_on_the_day_it_is_entered()
    {
        var product = Value(Create(quantity: 0));
        var entered = Make.Today.AddDays(3);

        Succeeded(product.RecordPurchase(4, entered));

        Assert.Equal(4, product.QuantityInStorage);
        Assert.Equal(entered, product.LastRestock);
    }

    [Fact]
    public void A_refused_purchase_leaves_the_restock_date_alone()
    {
        var product = Value(Create(quantity: 0));

        _ = product.RecordPurchase(0, Make.Today);

        Assert.Null(product.LastRestock);
    }

    [Fact]
    public void Product_names_are_trimmed_and_at_most_80_characters()
    {
        Assert.Equal("Rice 1kg", Value(ProductName.Create(" Rice 1kg ")).Name);
        Assert.Equal(
            ["(root): name.tooLong { max = 80 }"],
            Issues(ProductName.Create(new string('a', 81)))
        );
    }

    private static Domain.Common.Results.Result<Product> Create(
        int quantity = 10,
        DateOnly? nextRestock = null
    ) => Product.Create(Rice, quantity, Make.Money(30m), note: null, Make.Today, nextRestock);
}
