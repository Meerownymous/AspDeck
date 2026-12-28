using AspDeck.Null;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;

namespace AspDeck.Feature;

/// <summary>
/// Logging of an answered exception by the given function.
/// </summary>
// It throws as it is configured if another logging is there already.
public sealed class GivenLogging(Action<HttpContext, Exception> log) : FeatureEnvelope<ExceptionHandlerOptions>(
    (options, environment) =>
    {
        options.SuppressDiagnosticsCallback =
            new NullFallback<Func<ExceptionHandlerSuppressDiagnosticsContext, bool>, Func<ExceptionHandlerSuppressDiagnosticsContext, bool>>(
                options.SuppressDiagnosticsCallback,
                _ => throw new InvalidOperationException(
                    "An OnError has two features for its log, such as Logging and NoLogging. "
                    + $"Keep one of them in the environment {environment.EnvironmentName}."
                ),
                () => answered =>
                {
                    log(answered.HttpContext, answered.Exception);
                    return true;
                }
            ).Value();
    }
);
