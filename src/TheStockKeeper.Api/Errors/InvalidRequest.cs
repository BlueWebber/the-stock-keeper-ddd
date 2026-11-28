using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using TheStockKeeper.Domain.Common.Results;

namespace TheStockKeeper.Api.Errors;

// Exercise 13b (D4): the framework's own 400s in the same shape as every other failure, with codes. The codes come from
// the framework's hooks (the message accessors and [Required]'s ErrorMessage return RequestErrors codes), never from
// parsing its English messages. Registered as ApiBehaviorOptions.InvalidModelStateResponseFactory in AddApi.
internal static class InvalidRequest
{
    public static IActionResult Respond(ActionContext context)
    {
        var logger = context
            .HttpContext.RequestServices.GetRequiredService<ILoggerFactory>()
            .CreateLogger(typeof(InvalidRequest));

        List<KeyValuePair<string, ModelStateEntry?>> entries =
        [
            .. context.ModelState.Where(entry => entry.Value is { Errors.Count: > 0 }),
        ];

        // When the body can't be read, the framework also reports what follows from it (the action's parameter "is
        // required"): the unreadable body is the whole story.
        if (entries.Any(entry => IsBody(entry.Key)))
        {
            entries = [.. entries.Where(entry => IsBody(entry.Key))];
        }

        List<Issue> issues = [];
        foreach (var (key, entry) in entries)
        {
            foreach (var error in entry!.Errors)
            {
                issues.Add(IssueFor(key, error, logger));
            }
        }

        var problem = WireProblem.Build(
            issues,
            StatusCodes.Status400BadRequest,
            context.HttpContext
        );
        return new ObjectResult(problem)
        {
            StatusCode = StatusCodes.Status400BadRequest,
            ContentTypes = { "application/problem+json" },
        };
    }

    // "" (an empty body) and "$" (the JSON document) mean the whole body; "$.copyId" is a place inside it.
    private static bool IsBody(string key) =>
        key is "" or "$" || key.StartsWith("$.") || key.StartsWith("$[");

    private static Issue IssueFor(string key, ModelError error, ILogger logger)
    {
        var code =
            IsBody(key) || error.Exception is not null ? RequestErrors.Malformed
            : RequestErrors.All.Contains(error.ErrorMessage) ? error.ErrorMessage
            : Unknown(key, error, logger);

        // The JSON path is already spelled like the wire ("$.address.street"); a property or route key is a plain name.
        var field =
            key.StartsWith("$.") ? key[2..]
            : key is "$" ? ""
            : key;
        string[] path = field.Length is 0 ? [] : [.. field.Split('.').SelectMany(Segments)];
        return new Issue(path, new Reason(code), isGeneral: path.Length is 0);
    }

    // The framework spells a collection item as one segment, "lines[0]"; our wire places it twice, as Under("lines")
    // then Under("1"): the item's own segment, counted from 1 like the line numbers the frontend speaks. So every
    // collection on the wire counts from 1, the framework's 400s and the handlers' failures alike.
    private static IEnumerable<string> Segments(string part)
    {
        var open = part.IndexOf('[');
        if (open < 0)
        {
            yield return part;
            yield break;
        }

        yield return part[..open];
        foreach (var index in part[(open + 1)..^1].Split("]["))
        {
            yield return (int.Parse(index, CultureInfo.InvariantCulture) + 1).ToString(
                CultureInfo.InvariantCulture
            );
        }
    }

    private static string Unknown(string key, ModelError error, ILogger logger)
    {
        logger.LogWarning(
            "A framework 400 has no code yet (sent as {Code}): {Key}: {Message}",
            RequestErrors.Invalid,
            key,
            error.ErrorMessage
        );
        return RequestErrors.Invalid;
    }
}
