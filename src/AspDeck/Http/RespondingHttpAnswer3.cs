using OneOf;

namespace AspDeck.Http;

/// <summary>
/// Answers to three outcomes of a method, one for each.
/// </summary>
public sealed class RespondingHttpAnswer<T0, T1, T2>(
    IRequestValue<OneOf<T0, T1, T2>> outcome,
    ICaseAnswer first,
    ICaseAnswer second,
    ICaseAnswer third
) : HttpAnswerEnvelope(
    new OutcomeHttpAnswer<OneOf<T0, T1, T2>>(
        outcome,
        value =>
            value.Match(
                first.Result,
                second.Result,
                third.Result
            ),
        endpoint =>
        {
            first.Describe<T0>(endpoint);
            second.Describe<T1>(endpoint);
            third.Describe<T2>(endpoint);
        }
    )
);
