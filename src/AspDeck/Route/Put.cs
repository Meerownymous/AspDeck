using Microsoft.AspNetCore.Builder;

namespace AspDeck.Route;

/// <summary>
/// Route that answers PUT requests with the result of a function.
/// </summary>
// A record among the parameters takes the JSON body: "/orders/{id}", (Guid id, NewOrder order) => …
public sealed class Put(string pattern, Delegate answer) : RouteEnvelope(
    endpoints => endpoints.MapPut(pattern, answer)
);
