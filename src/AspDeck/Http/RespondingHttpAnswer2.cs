using OneOf;

namespace AspDeck.Http;

/// <summary>
/// One answer for each of the two outcomes of a method.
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
