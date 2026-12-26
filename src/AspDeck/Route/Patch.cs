using Microsoft.AspNetCore.Builder;

namespace AspDeck.Route;

/// <summary>
/// Route that answers PATCH requests with the result of a function.
/// </summary>
// A record among the parameters takes the JSON body: "/orders/{id}", (Guid id, NewOrder order) => …
public sealed class Patch(string pattern, Delegate answer) : RouteEnvelope(
    endpoints => endpoints.MapPatch(pattern, answer)
);
