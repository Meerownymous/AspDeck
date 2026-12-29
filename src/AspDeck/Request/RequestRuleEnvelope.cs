using Microsoft.AspNetCore.Http;

namespace AspDeck.Request;

/// <summary>
/// Request rule that is made of the given function.
/// </summary>
public abstract class RequestRuleEnvelope(Func<HttpContext, Task<bool>> allows) : IRequestRule
{
    /// <summary>
    /// Request rule that behaves as the given object.
    /// </summary>
    public RequestRuleEnvelope(IRequestRule inner) : this(inner.Allows)
    { }

    public Task<bool> Allows(HttpContext request) => allows(request);
}
