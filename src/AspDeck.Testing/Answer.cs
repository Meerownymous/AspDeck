using System.Net;

namespace AspDeck.Testing;

/// <summary>
/// Status and body of an app's answer to a request.
/// </summary>
public sealed record Answer(HttpStatusCode Status, string Body);
