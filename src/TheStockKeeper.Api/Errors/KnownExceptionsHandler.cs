using Microsoft.AspNetCore.Diagnostics;
using TheStockKeeper.Domain.Common.Results;

namespace TheStockKeeper.Api.Errors;

internal sealed class KnownExceptionsHandler(IProblemDetailsService problemDetailsService)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken
    )
    {
        // Expected rejections are Results now, so every other exception is a bug. Returning false lets ASP.NET Core
        // answer a generic 500 *and log it*: since .NET 10, an exception reported as handled isn't logged.
        // In the loving memory of ImATeapot...
        if (exception is not BadHttpRequestException badRequest)
        {
            return false;
        }

        // A client error the framework throws (e.g. a body too large): its own status code, in the shape of every other
        // failure, with a code (13b). Its message is framework English for a developer, and can name internals, so it
        // isn't sent. Returning true marks it handled, so it isn't logged, which is right for a client's mistake.
        var code =
            badRequest.StatusCode is StatusCodes.Status413PayloadTooLarge
                ? RequestErrors.TooLarge
                : RequestErrors.Malformed;
        httpContext.Response.StatusCode = badRequest.StatusCode;

        return await problemDetailsService.TryWriteAsync(
            new ProblemDetailsContext
            {
                HttpContext = httpContext,
                Exception = exception,
                ProblemDetails = WireProblem.Build(
                    [new Issue([], new Reason(code), isGeneral: true)],
                    badRequest.StatusCode,
                    httpContext
                ),
            }
        );
    }
}
