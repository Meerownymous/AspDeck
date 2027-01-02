namespace AspDeck.Http;

/// <summary>
/// Value from a placeholder in the path of a request.
/// </summary>
public sealed class RouteValue<T>(string name) : RequestValueEnvelope<T>(
    new TextMappingRouteValue<T>(name, text => text)
)
    where T : notnull, IParsable<T>;
