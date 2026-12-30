using OneOf;

namespace AspDeck.Http;

/// <summary>
/// One answer for each of the four outcomes of a method.
/// </summary>
public sealed class RespondingHttpAnswer<T0, T1, T2, T3>(
    IRequestValue<OneOf<T0, T1, T2, T3>> outcome,
    ICaseAnswer first,
    ICaseAnswer second,
    ICaseAnswer third,
    ICaseAnswer fourth
) : HttpAnswerEnvelope(
    new OutcomeHttpAnswer<OneOf<T0, T1, T2, T3>>(
        outcome,
        value =>
            value.Match(
                first.Result,
                second.Result,
                third.Result,
                fourth.Result
            ),
        endpoint =>
        {
            first.Describe<T0>(endpoint);
            second.Describe<T1>(endpoint);
            third.Describe<T2>(endpoint);
            fourth.Describe<T3>(endpoint);
        }
    )
);
