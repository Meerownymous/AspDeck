using Microsoft.AspNetCore.Builder;

namespace AspDeck.Http;

/// <summary>
/// Answer that is made of the given functions.
/// </summary>
public abstract class HttpAnswerEnvelope(
    Func<Delegate> function,
    Action<RouteHandlerBuilder> configure
) : IHttpAnswer
{
    /// <summary>
    /// Answer that behaves like the given object.
    /// </summary>
    public HttpAnswerEnvelope(IHttpAnswer inner) : this(inner.Function, inner.Configure)
    { }

    public Delegate Function() => function();

    public void Configure(RouteHandlerBuilder endpoint) => configure(endpoint);
}
