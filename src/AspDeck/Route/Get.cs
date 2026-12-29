using AspDeck.Http;

namespace AspDeck.Route;

/// <summary>
/// Route that answers GET requests.
/// </summary>
public sealed class Get(string pattern, IHttpAnswer answer) : RouteEnvelope(
    new HttpMethodRoute("GET", pattern, answer)
)
{
    /// <summary>
    /// Route that answers with the result of a function.
    /// </summary>
    // A parameter of the function takes the value of the same name in the path: "/orders/{id}", (Guid id) => …
    public Get(string pattern, Delegate answer) : this(pattern, new AsHttpAnswer(answer))
    { }

    /// <summary>
    /// Route that answers with a list, read anew at each request.
    /// </summary>
    public Get(string pattern, IAsyncEnumerable<object> list) : this(pattern, () => list)
    { }
}
