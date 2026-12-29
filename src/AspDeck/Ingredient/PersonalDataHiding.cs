using AspDeck.LogLine;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that hides personal data ahead of every log target, if the app has a LogWithoutPersonalData.
/// </summary>
// It has to stand behind each ingredient that brings a logger factory, and throws as it is configured if one comes later.
public sealed class PersonalDataHiding() : IngredientEnvelope(
    new AsIngredient(
        builder =>
        {
            if (builder.Host.Properties.ContainsKey(nameof(LogWithoutPersonalData)))
                HidePersonalData(builder.Services);
        },
        Place.Address,
        RefuseOtherFactory
    )
)
{
    private static void HidePersonalData(IServiceCollection services)
    {
        var visible =
            services.Last(service => service.ServiceType == typeof(ILoggerFactory) && service.IsKeyedService is false);
        services
            .RemoveAll<ILoggerFactory>()
            .Add(
                Keyed(visible)
            );
        services
            .AddKeyedSingleton<ILoggerFactory>(
                typeof(PersonalDataHidingLoggers),
                (provider, _) =>
                    new PersonalDataHidingLoggers(
                        provider.GetRequiredKeyedService<ILoggerFactory>(typeof(LogWithoutPersonalData)),
                        provider
                            .GetKeyedServices<Func<object[], ILookup<object, object>>>(typeof(LogWithoutPersonalData))
                            .ToArray()
                    )
            ).AddSingleton<ILoggerFactory>(provider =>
                provider.GetRequiredKeyedService<ILoggerFactory>(typeof(PersonalDataHidingLoggers))
            ).PostConfigure<LoggerFactoryOptions>(options =>
                options.ActivityTrackingOptions &=
                    ActivityTrackingOptions.SpanId | ActivityTrackingOptions.TraceId | ActivityTrackingOptions.ParentId
                    | ActivityTrackingOptions.TraceFlags
            );
    }

    private static ServiceDescriptor Keyed(ServiceDescriptor visible) =>
        visible switch
        {
            { ImplementationInstance: { } instance } =>
                new(typeof(ILoggerFactory), typeof(LogWithoutPersonalData), instance),
            { ImplementationFactory: { } factory } =>
                new(typeof(ILoggerFactory), typeof(LogWithoutPersonalData), (services, _) => factory(services), visible.Lifetime),
            { ImplementationType: { } implementation } =>
                new(typeof(ILoggerFactory), typeof(LogWithoutPersonalData), implementation, visible.Lifetime),
            _ => throw new InvalidOperationException("The app has a logger factory that nothing makes.")
        };

    private static void RefuseOtherFactory(WebApplication app)
    {
        if (
            app.Services
                .GetKeyedServices<ILoggerFactory>(typeof(PersonalDataHidingLoggers))
                .Any(hiding => ReferenceEquals(hiding, app.Services.GetRequiredService<ILoggerFactory>()) is false)
        )
            throw new InvalidOperationException(
                $"The app has a {nameof(LogWithoutPersonalData)}, and a logger factory that was added later logs past it. "
                + "Add that factory in an ingredient."
            );
    }
}
