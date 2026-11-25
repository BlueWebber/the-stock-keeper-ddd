using Microsoft.Extensions.Options;
using Npgsql;

namespace TheStockKeeper.Infrastructure.Persistence;

// Bound from the standard "ConnectionStrings" section, so the usual sources keep working: appsettings, user secrets,
// and the environment variable ConnectionStrings__StockKeeperContext.
internal sealed record DatabaseOptions
{
    public const string SectionName = "ConnectionStrings";
    public const string EnvVariableName = SectionName + "__" + nameof(StockKeeperContext);

    // The connection string's parameters that must be there; the driver's defaults for anything else.
    private static readonly string[] RequiredKeys = [nameof(NpgsqlConnectionStringBuilder.Host)];

    public string StockKeeperContext { get; init; } = "";

    // Used by Validate(...) with ValidateOnStart: a missing or malformed connection string stops the app at startup,
    // naming the key, instead of failing on the first request that touches the database.
    public static bool IsValidOrThrow(DatabaseOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.StockKeeperContext))
        {
            throw Invalid("must not be empty or whitespace");
        }

        try
        {
            var builder = new NpgsqlConnectionStringBuilder(options.StockKeeperContext);
            foreach (var key in RequiredKeys)
            {
                if (!builder.ShouldSerialize(key))
                {
                    throw Invalid($"is missing the required parameter {key}");
                }
            }
        }
        catch (ArgumentException)
        {
            throw Invalid("is malformed");
        }

        return true;
    }

    private static OptionsValidationException Invalid(string message) =>
        new(
            Options.DefaultName,
            typeof(DatabaseOptions),
            [$"{SectionName}:{nameof(StockKeeperContext)} {message}"]
        );
}
