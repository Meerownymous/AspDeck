using Eluvion.Craft;
using Replycate;

namespace AspDeck.Tests.Eluvion;

/// <summary>
/// Done when the database has answered within three seconds.
/// </summary>
public sealed class DatabaseAnswer(IDatabase database)
    : CraftEnvelope<ValueTuple, Done>(async (_, cancel) =>
    {
        await database.Ping(cancel)
            .WaitAsync(
                TimeSpan.FromSeconds(3),
                cancel
            );
        return new Done();
    });
