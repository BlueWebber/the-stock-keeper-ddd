namespace TheStockKeeper.Application.Time;

// The stock keeper's local time. The app assumes Egypt throughout (phone numbers, EGP), so local means Cairo.
public interface ILocalTimeProvider
{
    DateOnly Today();

    // The current instant in UTC (Kind = Utc), for timestamps stored in the database.
    DateTime UtcNow();
}
