using Microsoft.AspNetCore.Mvc;
using TheStockKeeper.Domain.Common.Results;

namespace TheStockKeeper.Api.Errors;

// The edge: a Result that isn't a success, turned into the ProblemDetails the client receives. An extension, so the
// Domain (where Result lives) never references ASP.NET. The body itself is WireProblem's (shape B, the same for every
// status); this only picks the status.
internal static class ResultExtensions
{
    private const string ProblemJson = "application/problem+json";

    public static IActionResult ToProblem(this Result result, ControllerBase controller) =>
        result switch
        {
            Success => throw SuccessIsNotAProblem(),
            Failure failure => failure.ToProblem(controller),
        };

    public static IActionResult ToProblem<T>(this Result<T> result, ControllerBase controller)
        where T : notnull =>
        result switch
        {
            Success<T> => throw SuccessIsNotAProblem(),
            Failure failure => failure.ToProblem(controller),
        };

    // One kind, one status. A new kind breaks this switch (CS8509) until its status is decided.
    private static IActionResult ToProblem(this Failure failure, ControllerBase controller) =>
        failure switch
        {
            Rejected rejected => Problem(
                rejected.Issues,
                StatusCodes.Status422UnprocessableEntity,
                controller
            ),
            NotFound notFound => Problem(
                notFound.Issues,
                StatusCodes.Status404NotFound,
                controller
            ),
            Conflict conflict => Problem(
                conflict.Issues,
                StatusCodes.Status409Conflict,
                controller
            ),
            Unavailable unavailable => Problem(
                unavailable.Issues,
                StatusCodes.Status503ServiceUnavailable,
                controller
            ),
        };

    private static InvalidOperationException SuccessIsNotAProblem() =>
        new($"Cannot convert, handle Success before calling {nameof(ToProblem)}");

    // An ObjectResult with the problem content type, as controller.Problem would return, but with WireProblem's body.
    private static ObjectResult Problem(
        IReadOnlyList<Issue> issues,
        int statusCode,
        ControllerBase controller
    ) =>
        new(WireProblem.Build(issues, statusCode, controller.HttpContext))
        {
            StatusCode = statusCode,
            ContentTypes = { ProblemJson },
        };
}
