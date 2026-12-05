using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace TheStockKeeper.Api.Tests.Support;

// The real API over HTTP, on a throwaway PostgreSQL database: created and migrated with the app's own migrations
// before the first test of a class, dropped after its last. Each test class gets its own (IClassFixture), so classes
// can't see each other's rows.
//
// The server comes from the same connection string the app uses (ConnectionStrings__StockKeeperContext, from the
// environment or the Api's git-ignored .env); only the database name is replaced. The role needs CREATEDB.
public class StockKeeperApi : IAsyncLifetime
{
    private const string Key = "ConnectionStrings__StockKeeperContext";

    // Internal to Infrastructure; reached by name so the tests don't need InternalsVisibleTo.
    private const string ContextType =
        "TheStockKeeper.Infrastructure.Persistence.StockKeeperContext, TheStockKeeper.Infrastructure";

    private readonly string _database = $"stock_keeper_test_{Guid.NewGuid():N}";
    private string _connectionString = "";
    private WebApplicationFactory<Program>? _factory;

    public HttpClient Client { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        _connectionString = new NpgsqlConnectionStringBuilder(ServerConnectionString())
        {
            Database = _database,
        }.ConnectionString;

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            host.UseEnvironment("Testing")
                .ConfigureAppConfiguration(
                    (_, config) =>
                        config.AddInMemoryCollection(
                            new Dictionary<string, string?>
                            {
                                ["ConnectionStrings:StockKeeperContext"] = _connectionString,
                            }
                        )
                );
            ConfigureHost(host);
        });
        Configure(_factory);

        using (var scope = _factory.Services.CreateScope())
        {
            var type = Type.GetType(ContextType, throwOnError: true)!;
            var context = (DbContext)scope.ServiceProvider.GetRequiredService(type);
            await context.Database.MigrateAsync(); // creates the database too
        }

        Client = _factory.CreateClient();
    }

    // For a fixture that adds to the app itself (a test-only controller). Called while the host is built.
    protected virtual void ConfigureHost(IWebHostBuilder host) { }

    // For a fixture that needs more than the in-memory test server (a real Kestrel, for its limits). Called before the
    // server starts.
    protected virtual void Configure(WebApplicationFactory<Program> factory) { }

    public async Task DisposeAsync()
    {
        Client.Dispose();
        if (_factory is not null)
        {
            await _factory.DisposeAsync();
        }

        NpgsqlConnection.ClearAllPools();
        var admin = new NpgsqlConnectionStringBuilder(_connectionString) { Database = "postgres" };
        await using var connection = new NpgsqlConnection(admin.ConnectionString);
        await connection.OpenAsync();
        await using var drop = new NpgsqlCommand(
            $"DROP DATABASE IF EXISTS \"{_database}\" WITH (FORCE)",
            connection
        );
        await drop.ExecuteNonQueryAsync();
    }

    private static string ServerConnectionString()
    {
        if (Environment.GetEnvironmentVariable(Key) is { Length: > 0 } fromEnvironment)
        {
            return fromEnvironment;
        }

        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (
            directory is not null
            && !File.Exists(Path.Combine(directory.FullName, "TheStockKeeper.slnx"))
        )
        {
            directory = directory.Parent;
        }

        var envFile = directory is null
            ? null
            : Path.Combine(directory.FullName, "src", "TheStockKeeper.Api", ".env");
        var line =
            envFile is not null && File.Exists(envFile)
                ? File.ReadLines(envFile)
                    .FirstOrDefault(l => l.StartsWith(Key + "=", StringComparison.Ordinal))
                : null;

        return line?[(Key.Length + 1)..].Trim()
            ?? throw new InvalidOperationException(
                $"The end-to-end tests need a PostgreSQL connection string: set {Key}, or put it in "
                    + "src/TheStockKeeper.Api/.env. Its role needs CREATEDB."
            );
    }
}
