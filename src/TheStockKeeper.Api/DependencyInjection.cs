using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using TheStockKeeper.Api.Errors;

namespace TheStockKeeper.Api;

public static class DependencyInjection
{
    public static IHostApplicationBuilder AddApi(this IHostApplicationBuilder builder)
    {
        var services = builder.Services;

        // Every error response goes through one writer (WireProblem): handler results via ToProblem, the framework's
        // 400s via InvalidRequest, and client-error exceptions via KnownExceptionsHandler. Anything else is a logged 500.
        services.AddProblemDetails();
        services.AddExceptionHandler<KnownExceptionsHandler>();

        services.AddControllers(options =>
        {
            // The framework's 400s key fields by their JSON names ("page"), like the 422s from ToProblem.
            options.ModelMetadataDetailsProviders.Add(
                new SystemTextJsonValidationMetadataProvider()
            );

            // The framework's model-binding messages are its localization hook, so they return our codes, and
            // InvalidRequest reads them as codes. (A missing [Required] field gets its code from the attribute.)
            var messages = options.ModelBindingMessageProvider;
            messages.SetMissingBindRequiredValueAccessor(_ => RequestErrors.Required);
            messages.SetMissingKeyOrValueAccessor(() => RequestErrors.Required);
            messages.SetValueMustNotBeNullAccessor(_ => RequestErrors.Required);
            messages.SetMissingRequestBodyRequiredValueAccessor(() => RequestErrors.Malformed);
            messages.SetAttemptedValueIsInvalidAccessor((_, _) => RequestErrors.InvalidValue);
            messages.SetNonPropertyAttemptedValueIsInvalidAccessor(_ => RequestErrors.InvalidValue);
            messages.SetUnknownValueIsInvalidAccessor(_ => RequestErrors.InvalidValue);
            messages.SetNonPropertyUnknownValueIsInvalidAccessor(() => RequestErrors.InvalidValue);
            messages.SetValueIsInvalidAccessor(_ => RequestErrors.InvalidValue);
            messages.SetValueMustBeANumberAccessor(_ => RequestErrors.InvalidValue);
            messages.SetNonPropertyValueMustBeANumberAccessor(() => RequestErrors.InvalidValue);
        });
        services.Configure<ApiBehaviorOptions>(options =>
            options.InvalidModelStateResponseFactory = InvalidRequest.Respond
        );
        services.AddOpenApi();

        return builder;
    }
}
