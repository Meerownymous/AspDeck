using AspDeck.Http;

namespace AspDeck.Tests.Http;

/// <summary>
/// Shop from a header of the request.
/// </summary>
public sealed class ShopHeaderValue() : RequestValueEnvelope<string>(request =>
    request.Request.Headers["Shop"] is [{ } shop]
        ? shop
        : new RefusedRequest(400)
);
