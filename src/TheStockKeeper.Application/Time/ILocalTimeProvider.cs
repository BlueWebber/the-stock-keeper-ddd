namespace TheStockKeeper.Application.Time;

// The stock keeper's local time. The app assumes Egypt throughout (phone numbers, EGP), so local means Cairo.
public interface ILocalTimeProvider
{
    DateOnly Today();
}
