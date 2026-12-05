using System.Net;
using System.Text.Json;

namespace TheStockKeeper.Api.Tests.Support;

// Reads the API's error body (WireProblem): "errors" per field and "generalErrors". Each entry is spelled
// "field: code { name = value }", the field "(general)" for generalErrors and the values as raw JSON, so an assertion
// reads like the contract the client sees.
internal static class Wire
{
    public static async Task<IReadOnlyList<string>> Problem(
        HttpResponseMessage response,
        HttpStatusCode expected
    )
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(
            response.StatusCode == expected,
            $"Expected {(int)expected}, got {(int)response.StatusCode}: {body}"
        );

        using var document = JsonDocument.Parse(body);
        var root = document.RootElement;
        List<string> issues = [];

        if (root.TryGetProperty("errors", out var errors))
        {
            foreach (var field in errors.EnumerateObject())
            {
                issues.AddRange(
                    field.Value.EnumerateArray().Select(entry => $"{field.Name}: {Spell(entry)}")
                );
            }
        }

        if (root.TryGetProperty("generalErrors", out var general))
        {
            issues.AddRange(general.EnumerateArray().Select(entry => $"(general): {Spell(entry)}"));
        }

        return issues;
    }

    public static async Task<JsonElement> Json(
        HttpResponseMessage response,
        HttpStatusCode expected
    )
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(
            response.StatusCode == expected,
            $"Expected {(int)expected}, got {(int)response.StatusCode}: {body}"
        );
        return JsonDocument.Parse(body).RootElement.Clone();
    }

    private static string Spell(JsonElement entry)
    {
        var code = entry.GetProperty("code").GetString();
        if (!entry.TryGetProperty("parameters", out var parameters))
        {
            return code!;
        }

        var spelled = parameters
            .EnumerateObject()
            .Select(parameter => $"{parameter.Name} = {parameter.Value.GetRawText()}");
        return $"{code} {{ {string.Join(", ", spelled)} }}";
    }
}
