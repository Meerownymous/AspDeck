using System.Collections.Concurrent;
using AspDeck.Feature;
using AspDeck.Host;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Logger;
using Microsoft.AspNetCore.Builder;

namespace AspDeck.Tests.Host;

/// <summary>
/// App that throws on every GET request to /orders and notes its log in the given queue.
/// </summary>
public sealed class FailingApp(
    string environment,
    ConcurrentQueue<string> messages,
    params IIngredient[] ingredients
) : HostEnvelope(
    () =>
        new TestedApp(
            () => WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment }),
            new Log(
                new ProviderTarget(() =>
                    new GivenLoggerProvider(new MessageNotingLogger(messages))
                )
            ),
            new Routes(
                new Get("/orders", string () => throw new InvalidOperationException("sold out"))
            ),
            new JoinedIngredient(ingredients)
        )
);
