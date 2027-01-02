using Microsoft.AspNetCore.Builder;

namespace AspDeck.Route;

/// <summary>
/// Change made by the given function.
/// </summary>
public abstract class EndpointChangeEnvelope(Action<EndpointBuilder> addTo) : IEndpointChange
{
    public void AddTo(EndpointBuilder endpoint) => addTo(endpoint);
}
