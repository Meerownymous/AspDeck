namespace AspDeck.Http;

/// <summary>
/// Value of a request at a placeholder of its path.
/// </summary>
// A value that cannot be read refuses the request with 400, as it does for a function that takes the same value.
// It throws as its endpoint is built if the path lacks the placeholder.
public sealed class RouteValue<T>(string name) : RequestValueEnvelope<T>(
    new TextMappingRouteValue<T>(name, text => text)
)
    where T : notnull, IParsable<T>;
