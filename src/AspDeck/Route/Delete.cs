using AspDeck.Http;

namespace AspDeck.Route;

/// <summary>
/// Route that answers DELETE requests.
/// </summary>
public sealed class Delete(string pattern, IHttpAnswer answer) : RouteEnvelope(
    new HttpMethodRoute("DELETE", pattern, answer)
)
{
    /// <summary>
    /// Route that answers with the result of a function.
    /// </summary>
    // A parameter of the function takes the value of the same name in the path: "/orders/{id}", (Guid id) => …
    public Delete(string pattern, Delegate answer) : this(pattern, new AsHttpAnswer(answer))
    { }
}
