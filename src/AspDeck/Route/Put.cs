namespace AspDeck.Route;

/// <summary>
/// Route that answers PUT requests with the result of a function.
/// </summary>
// A record among the parameters takes the JSON body: "/orders/{id}", (Guid id, NewOrder order) => …
public sealed class Put(string pattern, Delegate answer) : RouteEnvelope(
    new HttpMethodRoute("PUT", pattern, answer)
);
