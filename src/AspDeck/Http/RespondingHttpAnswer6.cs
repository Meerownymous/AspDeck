using OneOf;

namespace AspDeck.Http;

/// <summary>
/// One answer for each of the six outcomes of a method.
/// </summary>
public sealed class RespondingHttpAnswer<T0, T1, T2, T3, T4, T5>(
    IRequestValue<OneOf<T0, T1, T2, T3, T4, T5>> outcome,
    ICaseAnswer first,
    ICaseAnswer second,
    ICaseAnswer third,
    ICaseAnswer fourth,
    ICaseAnswer fifth,
    ICaseAnswer sixth
) : HttpAnswerEnvelope(
    new OutcomeHttpAnswer<OneOf<T0, T1, T2, T3, T4, T5>>(
        outcome,
        value =>
            value.Match(
                first.Result,
                second.Result,
                third.Result,
                fourth.Result,
                fifth.Result,
                sixth.Result
            ),
        endpoint =>
        {
            first.Describe<T0>(endpoint);
            second.Describe<T1>(endpoint);
            third.Describe<T2>(endpoint);
            fourth.Describe<T3>(endpoint);
            fifth.Describe<T4>(endpoint);
            sixth.Describe<T5>(endpoint);
        }
    )
);
