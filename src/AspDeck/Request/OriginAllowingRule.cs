namespace AspDeck.Request;

/// <summary>
/// Request rule that also allows every request of the named websites.
/// </summary>
// A name is an origin, such as https://shop.example. It throws at each request if a name is no origin.
public sealed class OriginAllowingRule(IRequestRule inner, params string[] origins) : RequestRuleEnvelope(
    new KnownOriginRule(
        inner,
        new Lazy<string[]>(() => [.. new NormalizedOrigins(origins)])
    )
)
{
    private sealed class KnownOriginRule(IRequestRule inner, Lazy<string[]> origins) : RequestRuleEnvelope(
        async request =>
            origins.Value.Contains($"{request.Request.Headers.Origin}")
            || await inner.Allows(request)
    );
}
