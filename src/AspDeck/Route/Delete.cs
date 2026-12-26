using Microsoft.AspNetCore.Builder;

namespace AspDeck.Route;

/// <summary>
/// Route that answers DELETE requests with the result of a function.
/// </summary>
// A parameter of the function takes the value of the same name in the path: "/orders/{id}", (Guid id) => …
public sealed class Delete(string pattern, Delegate answer) : RouteEnvelope(
    endpoints => endpoints.MapDelete(pattern, answer)
);
