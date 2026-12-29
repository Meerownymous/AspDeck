using System.Collections.Concurrent;
using AspDeck.Feature;
using AspDeck.Host;
using AspDeck.Ingredient;
using AspDeck.Testing;
using AspDeck.Tests.Logger;
using Microsoft.Extensions.Logging;

namespace AspDeck.Tests.Host;

/// <summary>
/// App that notes every line of its log, with its values and scopes.
/// </summary>
public sealed class NotingApp(ConcurrentQueue<string> notes, params IIngredient[] ingredients) : HostEnvelope(
    () =>
        new TestedApp(
            new JoinedIngredient(ingredients),
            new AsIngredient(builder => builder.Logging.SetMinimumLevel(LogLevel.Trace)),
            new Log(
                new ProviderTarget(() => new ContentNotingLoggerProvider(notes))
            )
        )
);
