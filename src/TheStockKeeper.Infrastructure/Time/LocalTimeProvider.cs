using TheStockKeeper.Application.Time;

namespace TheStockKeeper.Infrastructure.Time;

// Local means Cairo: the app assumes Egypt throughout. An IANA ID, which works on Windows and Linux alike.
internal sealed class LocalTimeProvider : TimeProvider, ILocalTimeProvider
{
    public override TimeZoneInfo LocalTimeZone =>
        TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");

    public DateOnly Today() => DateOnly.FromDateTime(GetLocalNow().DateTime);

    public DateTime UtcNow() => GetUtcNow().UtcDateTime;
}
