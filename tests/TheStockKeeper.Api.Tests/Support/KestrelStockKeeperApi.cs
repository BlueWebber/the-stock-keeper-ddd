using Microsoft.AspNetCore.Mvc.Testing;

namespace TheStockKeeper.Api.Tests.Support;

// The API on a real Kestrel server instead of the in-memory test server, which doesn't enforce Kestrel's limits.
// The request body limit is lowered so the 413 test doesn't need to send 30 MB.
public sealed class KestrelStockKeeperApi : StockKeeperApi
{
    public const long MaxRequestBodySize = 64 * 1024;

    protected override void Configure(WebApplicationFactory<Program> factory) =>
        factory.UseKestrel(kestrel => kestrel.Limits.MaxRequestBodySize = MaxRequestBodySize);
}
