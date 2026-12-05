using TheStockKeeper.Domain.Common.Results;
using Xunit.Sdk;

namespace TheStockKeeper.Domain.Tests.Support;

// Reads results in tests. Issues are spelled "place: reason", the place as the path's segments joined by dots,
// "(general)" for the whole request and "(root)" for something nobody placed yet, the reason as Reason.ToString
// ("name.tooLong { max = 128 }"), so a failing assertion shows exactly what came back.
internal static class Outcome
{
    public static T Value<T>(Result<T> result)
        where T : notnull =>
        result is Success<T> { Content: var content }
            ? content
            : throw new XunitException($"Expected a success, got: {Describe(result.GetFailure())}");

    public static void Succeeded(Result result)
    {
        if (result is Failure failure)
        {
            throw new XunitException($"Expected a success, got: {Describe(failure)}");
        }
    }

    public static IReadOnlyList<string> Issues(Result result) => Spell(result.GetFailure());

    public static IReadOnlyList<string> Issues<T>(Result<T> result)
        where T : notnull => Spell(result.GetFailure());

    public static object Kind(Result result) => result.GetFailure().Value;

    public static object Kind<T>(Result<T> result)
        where T : notnull => result.GetFailure().Value;

    private static IReadOnlyList<string> Spell(Failure failure) =>
        [.. failure.Issues.Select(Spell)];

    private static string Spell(Issue issue)
    {
        var place =
            issue.IsGeneral ? "(general)"
            : issue.Path.Count is 0 ? "(root)"
            : string.Join('.', issue.Path);
        return $"{place}: {issue.Reason}";
    }

    private static string Describe(Failure failure) => string.Join("; ", Spell(failure));
}
