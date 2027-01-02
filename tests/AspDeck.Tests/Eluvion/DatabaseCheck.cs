using Eluvion.Seed;
using Eluvion.UseCase;
using OneOf;
using Replycate;

namespace AspDeck.Tests.Eluvion;

/// <summary>
/// Done if the database answers, or Unavailable.
/// </summary>
public sealed class DatabaseCheck(IDatabase database)
    : UseCaseEnvelope<ValueTuple, OneOf<Done, Unavailable>>(wish =>
        wish.CraftOrElse(
            new DatabaseAnswer(database),
            (Exception _) =>
                new Unavailable("The database does not answer.")
        )
    );
