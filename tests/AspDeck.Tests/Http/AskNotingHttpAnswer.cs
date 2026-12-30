using AspDeck.Http;

namespace AspDeck.Tests.Http;

/// <summary>
/// Answer that notes each time somebody asks for its function.
/// </summary>
public sealed class AskNotingHttpAnswer(Action note) : HttpAnswerEnvelope(
    () =>
    {
        note();
        return () => "orders";
    },
    _ => { }
);
