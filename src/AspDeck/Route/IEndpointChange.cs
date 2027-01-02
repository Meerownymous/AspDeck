using Microsoft.AspNetCore.Builder;

namespace AspDeck.Route;

/// <summary>
/// Change of an endpoint.
/// </summary>
public interface IEndpointChange
{
    /// <summary>
    /// Changes the given endpoint.
    /// </summary>
    void AddTo(EndpointBuilder endpoint);
}
