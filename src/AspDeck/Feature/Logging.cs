using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AspDeck.Feature;

/// <summary>
/// Logging of an answered exception at the given level.
/// </summary>
public sealed class Logging(LogLevel level) : FeatureEnvelope<ExceptionHandlerOptions>(
    new GivenLogging((context, exception) =>
        context.RequestServices
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("AspDeck.OnError")
            .Log(level, exception, "A request failed.")
    )
);
