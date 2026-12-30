using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that logs each StartWarning of an app, or throws them all as one exception if there is a StopAtWarnings.
/// </summary>
public sealed class StartWarningsReport() : IngredientEnvelope(
    new AsIngredient(builder =>
        builder.Services.AddSingleton<IHostedService>(services =>
            new ActionAfterStart(() => Report(services))
        )
    )
)
{
    private static void Report(IServiceProvider services)
    {
        var warnings =
            services
                .GetKeyedServices<Func<IServiceProvider, string[]>>(typeof(StartWarning))
                .SelectMany(warning => warning(services))
                .ToArray();
        if (warnings.Length > 0 && StopsAtWarnings(services))
            throw new InvalidOperationException(
                $"The app has a {nameof(StopAtWarnings)} and does not start. {string.Join(" ", warnings)}"
            );
        foreach (var warning in warnings)
            services
                .GetRequiredService<ILoggerFactory>()
                .CreateLogger("AspDeck.WebApp")
                .LogWarning("{Warning}", warning);
    }

    private static bool StopsAtWarnings(IServiceProvider services) =>
        services
            .GetKeyedServices<string>(typeof(StopAtWarnings))
            .Any();

    private sealed class ActionAfterStart(Action action) : IHostedLifecycleService
    {
        public Task StartingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task StartedAsync(CancellationToken cancellationToken)
        {
            action();
            return Task.CompletedTask;
        }

        public Task StoppingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task StoppedAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
