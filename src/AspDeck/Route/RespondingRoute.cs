namespace AspDeck.Route;

/// <summary>
/// Given route with the answer added.
/// </summary>
public sealed class RespondingRoute<T>(TakingRoute<T> route, IHttpAnswer answer) : RouteEnvelope(
    new TakingRoute<T>(route, answer)
);
