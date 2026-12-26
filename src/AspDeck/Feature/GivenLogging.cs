using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace AspDeck.Feature;

/// <summary>
/// Logging of an answered exception by the given function.
/// </summary>
// It throws as it is configured if another logging is there already.
public sealed class GivenLogging(Action<HttpContext, Exception> log) : FeatureEnvelope<ExceptionHandlerOptions>(
    (options, environment) =>
    {
        // ASP.NET has null here until somebody sets it.
#pragma warning disable STRICT1016
        if (options.SuppressDiagnosticsCallback != null)
#pragma warning restore STRICT1016
            throw new InvalidOperationException(
                "An OnError has two features for its log, such as Logging and NoLogging. "
                + $"Keep one of them in the environment {environment.EnvironmentName}."
            );
        options.SuppressDiagnosticsCallback = answered =>
        {
            log(answered.HttpContext, answered.Exception);
            // ASP.NET then leaves out its own log.
            return true;
        };
    }
);
