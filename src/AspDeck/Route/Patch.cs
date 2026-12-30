using AspDeck.Http;

namespace AspDeck.Route;

/// <summary>
/// Route that answers PATCH requests.
/// </summary>
public sealed class Patch(string pattern, IHttpAnswer answer) : RouteEnvelope(
    new HttpMethodRoute("PATCH", pattern, answer)
)
{
    /// <summary>
    /// Route that answers with the result of a function.
    /// </summary>
    // A record among the parameters takes the JSON body: "/orders/{id}", (Guid id, NewOrder order) => …
    public Patch(string pattern, Delegate answer) : this(pattern, new AsHttpAnswer(answer))
    { }
}
