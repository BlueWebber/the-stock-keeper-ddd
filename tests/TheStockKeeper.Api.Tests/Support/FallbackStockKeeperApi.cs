using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace TheStockKeeper.Api.Tests.Support;

// The API plus one test-only endpoint whose request has a validation attribute without a code, the kind of gap the
// request.invalid fallback exists for. The real API has none left, so the fallback can only be reached this way.
public sealed class FallbackStockKeeperApi : StockKeeperApi
{
    protected override void ConfigureHost(IWebHostBuilder host) =>
        host.ConfigureServices(services =>
            services.AddControllers().AddApplicationPart(typeof(UncodedController).Assembly)
        );
}

[ApiController]
[Route("test-only/uncoded")]
public sealed class UncodedController : ControllerBase
{
    [HttpGet]
    public IActionResult Get([FromQuery] UncodedRequest request) => Ok();
}

public sealed record UncodedRequest
{
    [Range(1, 10)] // no ErrorMessage: the framework's English message, which has no code
    public int Value { get; init; } = 1;
}
