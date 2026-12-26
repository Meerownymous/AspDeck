using System.Collections.Concurrent;
using AspDeck.Host;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Tests.Logger;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Logging;

namespace AspDeck.Tests.Ingredient;

/// <summary>
/// App that throws at every GET request to /orders and notes its log in the given queue.
/// </summary>
public sealed class FailingApp(
    string environment,
    string url,
    ConcurrentQueue<string> messages,
    IIngredient onError
) : HostEnvelope(
    () =>
        new WebApp(
            () => WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment }),
            new Url(url),
            new AsIngredient(
                builder =>
                    builder.Logging.AddProvider(
                        new GivenLoggerProvider(new NotingLogger(messages))
                    ),
                Place.Routes,
                _ => { }
            ),
            new Routes(
                new Get("/orders", string () => throw new InvalidOperationException("sold out"))
            ),
            onError
        )
);
