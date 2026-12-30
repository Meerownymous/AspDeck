using AspDeck.Http;

namespace AspDeck.Route;

/// <summary>
/// Route that answers PUT requests.
/// </summary>
public sealed class Put(string pattern, IHttpAnswer answer) : RouteEnvelope(
    new HttpMethodRoute("PUT", pattern, answer)
)
{
    /// <summary>
    /// Route that answers with the result of a function.
    /// </summary>
    // A record among the parameters takes the JSON body: "/orders/{id}", (Guid id, NewOrder order) => …
    public Put(string pattern, Delegate answer) : this(pattern, new AsHttpAnswer(answer))
    { }
}
