using System.Net;

namespace AspDeck.Testing;

/// <summary>
/// Status and body an app answers a request with.
/// </summary>
public sealed record Answer(HttpStatusCode Status, string Body);
