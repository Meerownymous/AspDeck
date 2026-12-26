using Microsoft.AspNetCore.Builder;

namespace AspDeck.Route;

/// <summary>
/// Route that answers POST requests with the result of a function.
/// </summary>
// A record among the parameters takes the JSON body: (NewOrder order) => …
public sealed class Post(string pattern, Delegate answer) : RouteEnvelope(
    endpoints => endpoints.MapPost(pattern, answer)
);
