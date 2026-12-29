using AspDeck.Http;

namespace AspDeck.Route;

/// <summary>
/// Route that answers POST requests.
/// </summary>
public sealed class Post(string pattern, IHttpAnswer answer) : RouteEnvelope(
    new HttpMethodRoute("POST", pattern, answer)
)
{
    /// <summary>
    /// Route that answers with the result of a function.
    /// </summary>
    // A record among the parameters takes the JSON body: (NewOrder order) => …
    public Post(string pattern, Delegate answer) : this(pattern, new AsHttpAnswer(answer))
    { }
}
