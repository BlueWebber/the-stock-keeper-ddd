using System.Net;
using System.Text;
using TheStockKeeper.Api.Tests.Support;

namespace TheStockKeeper.Api.Tests;

// The framework's own refusals (model binding, the JSON reader, the server's limits) answered in the same shape as
// every other failure, with codes from RequestErrors.
public sealed class RequestErrorsApiTests(StockKeeperApi api) : IClassFixture<StockKeeperApi>
{
    private readonly HttpClient _client = api.Client;

    [Fact]
    public async Task Broken_json_is_malformed_as_a_whole() =>
        Assert.Equal(
            ["(general): request.malformed"],
            await Wire.Problem(await Post("products", "not json"), HttpStatusCode.BadRequest)
        );

    [Fact]
    public async Task An_empty_body_is_malformed_as_a_whole() =>
        Assert.Equal(
            ["(general): request.malformed"],
            await Wire.Problem(await Post("products", ""), HttpStatusCode.BadRequest)
        );

    [Fact]
    public async Task A_value_of_the_wrong_json_type_is_malformed_at_its_field() =>
        Assert.Equal(
            ["sellPrice: request.malformed"],
            await Wire.Problem(
                await Post("products", "{ \"name\": \"Tea\", \"sellPrice\": \"cheap\" }"),
                HttpStatusCode.BadRequest
            )
        );

    [Fact]
    public async Task A_query_value_that_is_not_a_number_is_an_invalid_value() =>
        Assert.Equal(
            ["page: request.invalidValue"],
            await Wire.Problem(
                await _client.GetAsync("products?page=two"),
                HttpStatusCode.BadRequest
            )
        );

    [Theory]
    [InlineData("people?role=Customer&page=0")]
    [InlineData("products?page=0")]
    [InlineData("invoices?page=0")]
    public async Task A_page_below_one_is_refused_by_the_handler_with_its_own_code(string path) =>
        Assert.Equal(
            ["page: page.lessThanOne"],
            await Wire.Problem(await _client.GetAsync(path), HttpStatusCode.UnprocessableEntity)
        );

    private Task<HttpResponseMessage> Post(string path, string json) =>
        _client.PostAsync(path, new StringContent(json, Encoding.UTF8, "application/json"));
}

// On a real Kestrel server: the in-memory test server doesn't enforce the request body limit.
public sealed class TooLargeRequestApiTests(KestrelStockKeeperApi api)
    : IClassFixture<KestrelStockKeeperApi>
{
    [Fact]
    public async Task A_body_larger_than_the_server_accepts_is_a_413_in_the_same_shape()
    {
        var tooLarge = new string('a', (int)KestrelStockKeeperApi.MaxRequestBodySize + 1);
        var body = new StringContent(
            $"{{ \"name\": \"{tooLarge}\", \"sellPrice\": 1 }}",
            Encoding.UTF8,
            "application/json"
        );

        Assert.Equal(
            ["(general): request.tooLarge"],
            await Wire.Problem(
                await api.Client.PostAsync("products", body),
                HttpStatusCode.RequestEntityTooLarge
            )
        );
    }
}

// A test-only endpoint (FallbackStockKeeperApi): the real API has no framework refusal without a code left.
public sealed class UncodedRefusalApiTests(FallbackStockKeeperApi api)
    : IClassFixture<FallbackStockKeeperApi>
{
    [Fact]
    public async Task A_refusal_with_no_code_yet_falls_back_to_request_invalid() =>
        Assert.Equal(
            ["value: request.invalid"],
            await Wire.Problem(
                await api.Client.GetAsync("test-only/uncoded?value=0"),
                HttpStatusCode.BadRequest
            )
        );
}
