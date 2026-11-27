using System.Globalization;
using TheStockKeeper.Domain.Common.Results;

namespace TheStockKeeper.Domain.Common;

// An amount of money in the stock keeper's only currency, the Egyptian pound (EGP): 100 piastres to the pound, so at
// most two decimals. Systems with several currencies store the currency too, and refuse to add amounts in different
// ones; one currency, so it's left out here. (Copied from the learning repo's Money, Exercise 08.)
public sealed record Money : IComparable<Money>, IReconstitutable<Money, decimal>
{
    public decimal Amount { get; }

    private Money(decimal amount)
    {
        Amount = amount;
    }

    public static Money Zero { get; } = new(0m);

    public static Money FromStorage(decimal amount)
    {
        return new Money(amount);
    }

    public static Result<Money> Of(decimal amount)
    {
        // rule: not negative
        if (amount < 0m)
        {
            return new Rejected(MoneyErrors.Negative);
        }

        // rule: whole piastres
        if (decimal.Round(amount, 2) != amount)
        {
            return new Rejected(MoneyErrors.FractionOfPiastre);
        }

        return new Success<Money>(new Money(amount));
    }

    public static Money operator +(Money left, Money right) => new(left.Amount + right.Amount);

    // Throws if the result would be negative: callers check first, so reaching it is a bug.
    public static Money operator -(Money left, Money right) =>
        Of(left.Amount - right.Amount)
            .Expect("a difference of amounts should not be negative (callers check first)");

    public static Money operator *(Money money, int times) =>
        Of(money.Amount * times).Expect("an amount times a count should be a valid amount");

    public static Money operator *(Money money, decimal factor) =>
        Of(decimal.Round(money.Amount * factor, 2, MidpointRounding.AwayFromZero))
            .Expect("an amount times a non-negative factor should be a valid amount");

    public static Money Min(Money left, Money right) => left <= right ? left : right;

    public static Money Max(Money left, Money right) => left >= right ? left : right;

    public int CompareTo(Money? other) => other is null ? 1 : Amount.CompareTo(other.Amount);

    public static bool operator <(Money left, Money right) => left.Amount < right.Amount;

    public static bool operator >(Money left, Money right) => left.Amount > right.Amount;

    public static bool operator <=(Money left, Money right) => left.Amount <= right.Amount;

    public static bool operator >=(Money left, Money right) => left.Amount >= right.Amount;

    public override string ToString() => Amount.ToString("0.00", CultureInfo.InvariantCulture);
}
