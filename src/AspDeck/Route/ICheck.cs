using Microsoft.AspNetCore.Builder;

namespace AspDeck.Route;

/// <summary>
/// Check that an endpoint makes of each request.
/// </summary>
public interface ICheck
{
    /// <summary>
    /// Makes the given endpoint check its requests.
    /// </summary>
    void AddTo(EndpointBuilder endpoint);
}
