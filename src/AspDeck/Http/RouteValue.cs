namespace AspDeck.Http;

/// <summary>
/// Value from a placeholder in the path of a request.
/// </summary>
// If the value can't be read, the request is refused with 400, just like for a function that takes the same value. If the
// path doesn't have the placeholder, it throws when its endpoint is built.
public sealed class RouteValue<T>(string name) : RequestValueEnvelope<T>(
    new TextMappingRouteValue<T>(name, text => text)
)
    where T : notnull, IParsable<T>;
