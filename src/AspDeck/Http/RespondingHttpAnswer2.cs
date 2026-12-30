using OneOf;

namespace AspDeck.Http;

/// <summary>
/// Answers to two outcomes of a method, one for each.
/// </summary>
public sealed class RespondingHttpAnswer<T0, T1>(
    IRequestValue<OneOf<T0, T1>> outcome,
    ICaseAnswer first,
    ICaseAnswer second
) : HttpAnswerEnvelope(
    new OutcomeHttpAnswer<OneOf<T0, T1>>(
        outcome,
        value =>
            value.Match(
                first.Result,
                second.Result
            ),
        endpoint =>
        {
            first.Describe<T0>(endpoint);
            second.Describe<T1>(endpoint);
        }
    )
);
