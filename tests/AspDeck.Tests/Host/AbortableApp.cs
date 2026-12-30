using System.Collections.Concurrent;
using AspDeck.Feature;
using AspDeck.Host;
using AspDeck.Ingredient;
using AspDeck.Testing;
using AspDeck.Tests.Logger;
using Microsoft.AspNetCore.Builder;

namespace AspDeck.Tests.Host;

/// <summary>
/// App that notes its log and whose requests are aborted by a token.
/// </summary>
public sealed class AbortableApp(
    CancellationToken abort,
    ConcurrentQueue<string> messages,
    params IIngredient[] ingredients
) : HostEnvelope(
    () =>
        new TestedApp(
            new Log(
                new ProviderTarget(() =>
                    new GivenLoggerProvider(new MessageNotingLogger(messages))
                )
            ),
            new AsIngredient(Place.BeforeFiles, app => app.Use((request, next) =>
            {
                request.RequestAborted = abort;
                return next(request);
            })),
            new JoinedIngredient(ingredients)
        )
)
{
    /// <summary>
    /// App that doesn't note its log.
    /// </summary>
    public AbortableApp(CancellationToken abort, params IIngredient[] ingredients) : this(
        abort,
        new ConcurrentQueue<string>(),
        ingredients
    )
    { }
}
