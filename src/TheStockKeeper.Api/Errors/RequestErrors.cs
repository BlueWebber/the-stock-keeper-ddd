namespace TheStockKeeper.Api.Errors;

// Exercise 13b: codes for requests that don't fit the HTTP contract (the framework's 400s, and its client errors such as
// a body too large). Declared here because only the Api produces them. Constants, not Reasons: [Required(ErrorMessage =
// ...)] and the model-binding message accessors need a compile-time string; InvalidRequest turns them into reasons.
internal static class RequestErrors
{
    // The body can't be read: broken JSON, a value of the wrong JSON type, an empty body.
    public const string Malformed = "request.malformed";

    // A required field is missing.
    public const string Required = "request.required";

    // A route or query value can't be converted (not a number, not a GUID).
    public const string InvalidValue = "request.invalidValue";

    // The body is larger than the server accepts (a 413).
    public const string TooLarge = "request.tooLarge";

    // A date-time sent with an offset (Z, +02:00) where the contract takes local wall-clock time only.
    public const string OffsetNotAllowed = "request.offsetNotAllowed";

    // Anything the framework refused that has no code yet: a gap to close, so it's logged as a warning.
    public const string Invalid = "request.invalid";

    public static readonly IReadOnlySet<string> All = new HashSet<string>
    {
        Malformed,
        Required,
        InvalidValue,
        TooLarge,
        OffsetNotAllowed,
        Invalid,
    };
}
