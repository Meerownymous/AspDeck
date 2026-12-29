using Microsoft.AspNetCore.Builder;

namespace AspDeck.Http;

/// <summary>
/// Answer made of functions.
/// </summary>
public sealed class AsHttpAnswer(
    Delegate function,
    Action<RouteHandlerBuilder> configure
) : HttpAnswerEnvelope(() => function, configure)
{
    /// <summary>
    /// Answer that needs nothing of its endpoint.
    /// </summary>
    public AsHttpAnswer(Delegate function) : this(function, _ => { })
    { }
}
