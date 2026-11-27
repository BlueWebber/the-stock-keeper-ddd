using TheStockKeeper.Domain.Common.Results;

namespace TheStockKeeper.Domain.Common;

// Every rejection Money.Of can return, declared once.
public static class MoneyErrors
{
    public static readonly Reason Negative = new("money.negative");
    public static readonly Reason FractionOfPiastre = new("money.fractionOfPiastre");
}
