using Eluvion;
using Eluvion.Seed;
using Eluvion.UseCase;
using OneOf;
using Replycate;

namespace AspDeck.Tests.Eluvion;

/// <summary>
/// Done if the database answers, or Unavailable with the failure in the given log.
/// </summary>
public sealed class LoggedDatabaseCheck(IDatabase database, IEffect<Exception> log)
    : UseCaseEnvelope<ValueTuple, OneOf<Done, Unavailable>>(wish =>
        wish
            .CraftOrElse(
                new DatabaseAnswer(database),
                (Exception failure) => failure
            ).Effect(new LoggedFailure(log))
            .Craft(new AnswerAsHealth())
    );
