using Microsoft.AspNetCore.Builder;

namespace AspDeck.Http;

/// <summary>
/// Answer made of functions.
/// </summary>
public sealed class AsHttpAnswer(
    Delegate function,
    Action<RouteHandlerBuilder> configure
) : HttpAnswerEnvelope(
    () => function,
    endpoint =>
    {
        configure(endpoint);
        new UsualHttpAnswer(function)
            .Configure(endpoint);
    }
)
{
    /// <summary>
    /// Answer that needs nothing from its endpoint.
    /// </summary>
    public AsHttpAnswer(Delegate function) : this(function, _ => { })
    { }
}
