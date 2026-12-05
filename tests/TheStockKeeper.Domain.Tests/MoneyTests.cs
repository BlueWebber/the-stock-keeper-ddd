using TheStockKeeper.Domain.Common;
using TheStockKeeper.Domain.Common.Results;
using static TheStockKeeper.Domain.Tests.Support.Outcome;

namespace TheStockKeeper.Domain.Tests;

public sealed class MoneyTests
{
    [Theory]
    [InlineData("0")]
    [InlineData("30.5")]
    [InlineData("1250.75")]
    public void Whole_piastres_that_are_not_negative_are_money(string amount) =>
        Assert.Equal(decimal.Parse(amount), Value(Money.Of(decimal.Parse(amount))).Amount);

    [Fact]
    public void A_negative_amount_is_refused() =>
        Assert.Equal(["(root): money.negative"], Issues(Money.Of(-0.01m)));

    [Fact]
    public void A_fraction_of_a_piastre_is_refused() =>
        Assert.Equal(["(root): money.fractionOfPiastre"], Issues(Money.Of(1.005m)));

    [Fact]
    public void A_refusal_is_a_rejection() => Assert.IsType<Rejected>(Kind(Money.Of(-1m)));

    [Theory]
    [InlineData("10.25", "0.14", "1.44")] // 1.435 rounds away from zero
    [InlineData("0.05", "0.5", "0.03")] // 0.025 rounds away from zero
    [InlineData("100", "0.14", "14.00")]
    public void Multiplying_by_a_rate_rounds_half_away_from_zero(
        string amount,
        string rate,
        string expected
    ) => Assert.Equal(decimal.Parse(expected), (Pounds(amount) * decimal.Parse(rate)).Amount);

    [Fact]
    public void Prints_with_two_decimals_whatever_the_culture() =>
        Assert.Equal("30.50", Pounds("30.5").ToString());

    [Fact]
    public void A_negative_difference_is_a_bug_and_throws() =>
        Assert.Throws<InvalidOperationException>(() => Pounds("1") - Pounds("2"));

    [Fact]
    public void Equal_amounts_are_equal_money() => Assert.Equal(Pounds("30.50"), Pounds("30.5"));

    private static Money Pounds(string amount) => Value(Money.Of(decimal.Parse(amount)));
}
