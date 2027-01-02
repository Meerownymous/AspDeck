using Eluvion;
using Eluvion.Effect;
using OneOf;
using Replycate;

namespace AspDeck.Tests.Eluvion;

/// <summary>
/// Failure of a check, passed to the given log.
/// </summary>
public sealed class LoggedFailure(IEffect<Exception> log)
    : EffectEnvelope<OneOf<Done, Exception>>((answer, cancel) =>
        answer.Match(
            _ => Task.CompletedTask,
            failure => log.Act(failure, cancel)
        )
    );
