namespace AspDeck.Route;

/// <summary>
/// Route that answers with what it took from the request.
/// </summary>
public sealed class RespondingRoute<T>(TakingRoute<T> route, IHttpAnswer answer) : RouteEnvelope(
    new TakingRoute<T>(route, answer)
);
