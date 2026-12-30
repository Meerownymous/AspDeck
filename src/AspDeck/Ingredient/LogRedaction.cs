using AspDeck.LogLine;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that redacts personal data before it reaches any log target, if the app has a RedactedLog.
/// </summary>
// It throws during configuration if another logger factory is added to the app later.
public sealed class LogRedaction() : IngredientEnvelope(
    new AsIngredient(
        builder =>
        {
            if (builder.Host.Properties.ContainsKey(nameof(RedactedLog)))
                RedactLines(builder.Services);
        },
        Place.Address,
        RefuseOtherFactory
    )
)
{
    private static void RedactLines(IServiceCollection services)
    {
        var registration =
            services.Last(service => service.ServiceType == typeof(ILoggerFactory) && service.IsKeyedService is false);
        services
            .RemoveAll<ILoggerFactory>()
            .Add(
                Keyed(registration)
            );
        services
            .AddKeyedSingleton<ILoggerFactory>(
                typeof(RedactingLoggers),
                (provider, _) =>
                    new RedactingLoggers(
                        provider.GetRequiredKeyedService<ILoggerFactory>(typeof(RedactedLog)),
                        provider
                            .GetKeyedServices<Func<object[], ILookup<object, object>>>(typeof(RedactedLog))
                            .ToArray()
                    )
            ).AddSingleton<ILoggerFactory>(provider =>
                provider.GetRequiredKeyedService<ILoggerFactory>(typeof(RedactingLoggers))
            ).PostConfigure<LoggerFactoryOptions>(options =>
                options.ActivityTrackingOptions &=
                    ActivityTrackingOptions.SpanId | ActivityTrackingOptions.TraceId | ActivityTrackingOptions.ParentId
                    | ActivityTrackingOptions.TraceFlags
            );
    }

    private static ServiceDescriptor Keyed(ServiceDescriptor registration) =>
        registration switch
        {
            { ImplementationInstance: { } instance } =>
                new(typeof(ILoggerFactory), typeof(RedactedLog), instance),
            { ImplementationFactory: { } factory } =>
                new(typeof(ILoggerFactory), typeof(RedactedLog), (services, _) => factory(services), registration.Lifetime),
            { ImplementationType: { } implementation } =>
                new(typeof(ILoggerFactory), typeof(RedactedLog), implementation, registration.Lifetime),
            _ => throw new InvalidOperationException("The app has a logger factory that nothing makes.")
        };

    private static void RefuseOtherFactory(WebApplication app)
    {
        if (
            app.Services
                .GetKeyedServices<ILoggerFactory>(typeof(RedactingLoggers))
                .Any(hiding => ReferenceEquals(hiding, app.Services.GetRequiredService<ILoggerFactory>()) is false)
        )
            throw new InvalidOperationException(
                $"The app has a {nameof(RedactedLog)}, and a logger factory that was added later logs past it. "
                + "Add that factory in an ingredient."
            );
    }
}
