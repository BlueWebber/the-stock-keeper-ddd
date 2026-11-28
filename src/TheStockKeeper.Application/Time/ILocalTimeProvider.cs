namespace TheStockKeeper.Application.Time;

// The stock keeper's local time. The app assumes Egypt throughout (phone numbers, EGP), so local means Cairo.
public interface ILocalTimeProvider
{
    DateOnly Today();

    // The current instant in UTC (Kind = Utc), for timestamps stored in the database.
    DateTime UtcNow();

    // A Cairo wall-clock time as the UTC instant it names, or null when that wall-clock time never happened (skipped
    // when the clocks go forward). An ambiguous time (the repeated hour when they go back) is read as standard time.
    DateTime? ToUtc(DateTime local);

    // A UTC instant as Cairo wall-clock time (Kind = Unspecified, so it serializes without an offset).
    DateTime ToLocal(DateTime utc);
}
