using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using TheStockKeeper.Domain.Common.Results;
using MvcJsonOptions = Microsoft.AspNetCore.Mvc.JsonOptions;

namespace TheStockKeeper.Api.Errors;

// Exercise 13b: the one writer of failure bodies (shape B, Part 0 D). Every failure the client can see goes through
// here, whatever produced it: a handler's result (ToProblem), the framework's 400s (InvalidRequest), its client-error
// exceptions (KnownExceptionsHandler). So the wire format is decided in one place, and every status has the same body:
//
//   "errors":        { "copyId": [ { "code": "copy.alreadyOnLoan" } ] }                issues under a field
//   "generalErrors": [ { "code": "loan.limitReached", "parameters": { "max": 3 } } ]  issues about the whole request
//
// Each member is left out when it's empty, and "parameters" when a reason has none. No "detail" (D2): the client words
// every failure from its codes; "traceId" (from the ProblemDetailsFactory) is the handle for support.
internal static class WireProblem
{
    private const string ValidationTitle = "One or more validation errors occurred.";

    public static ProblemDetails Build(
        IEnumerable<Issue> issues,
        int statusCode,
        HttpContext httpContext
    )
    {
        List<Issue> all = [.. issues];

        // R19, R20
        // Every issue that reaches the edge is either named or general. One that is neither is a forgotten Under (or
        // AsGeneral) upstream: a bug, so it throws (a logged 500) rather than guessing where it belongs. Checked before
        // anything else, so it holds even where there's no request to answer.
        if (all.FirstOrDefault(issue => issue.Path.Count is 0 && !issue.IsGeneral) is { } unnamed)
        {
            throw new InvalidOperationException(
                $"An issue reached the edge without a name: \"{unnamed.Reason}\". Name it with Under, or make the "
                    + "result AsGeneral if it's about the whole request"
            );
        }

        var services = httpContext.RequestServices;

        // The HTTP contract spells field names like the JSON the client sent: the serializer's naming policy (camelCase
        // by default), applied to each path segment on its own (["Address", "AreaCode"] → "address.areaCode"), like the
        // framework's own 400s.
        var namingPolicy = services
            .GetRequiredService<IOptions<MvcJsonOptions>>()
            .Value.JsonSerializerOptions.PropertyNamingPolicy;

        // A refused request (400, 422) keeps the validation title; anything else gets its reason phrase ("Not Found",
        // "Conflict"), which the factory alone would replace with its own wording for some statuses.
        var title = statusCode
            is StatusCodes.Status400BadRequest
                or StatusCodes.Status422UnprocessableEntity
            ? ValidationTitle
            : ReasonPhrases.GetReasonPhrase(statusCode);
        var problem = services
            .GetRequiredService<ProblemDetailsFactory>()
            .CreateProblemDetails(httpContext, statusCode, title);

        // Issues arrive in canonical order (place, then code, then parameters), so each field's entries come out sorted,
        // and the fields in path order.
        Dictionary<string, List<Entry>> errors = [];
        List<Entry> general = [];
        foreach (var issue in all)
        {
            var entry = new Entry(
                issue.Reason.Code,
                issue.Reason.Parameters.Count is 0 ? null : issue.Reason.Parameters
            );
            if (issue.IsGeneral)
            {
                general.Add(entry);
                continue;
            }

            var field = string.Join(
                '.',
                issue.Path.Select(segment => namingPolicy?.ConvertName(segment) ?? segment)
            );
            if (!errors.TryGetValue(field, out var entries))
            {
                errors[field] = entries = [];
            }

            entries.Add(entry);
        }

        if (errors.Count > 0)
        {
            problem.Extensions["errors"] = errors;
        }

        if (general.Count > 0)
        {
            problem.Extensions["generalErrors"] = general;
        }

        return problem;
    }

    // One entry on the wire. Extension values are serialized by their runtime type, with the MVC JSON options, so the
    // properties come out as "code" and "parameters"; parameter names are written as declared (already lowerCamel).
    private sealed record Entry(
        string Code,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
            IReadOnlyDictionary<string, object>? Parameters
    );
}
