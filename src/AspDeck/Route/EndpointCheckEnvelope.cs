using Microsoft.AspNetCore.Builder;

namespace AspDeck.Route;

/// <summary>
/// Check that is made of the given function.
/// </summary>
public abstract class EndpointCheckEnvelope(Action<EndpointBuilder> addTo) : IEndpointCheck
{
    public void AddTo(EndpointBuilder endpoint) => addTo(endpoint);
}
