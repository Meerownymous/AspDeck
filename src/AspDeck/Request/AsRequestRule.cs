using Microsoft.AspNetCore.Http;

namespace AspDeck.Request;

/// <summary>
/// Request rule made of a function.
/// </summary>
public sealed class AsRequestRule(Func<HttpContext, Task<bool>> allows) : RequestRuleEnvelope(allows)
{
    /// <summary>
    /// Request rule that answers at once.
    /// </summary>
    public AsRequestRule(Func<HttpContext, bool> allows) : this(request =>
        Task.FromResult(
            allows(request)
        )
    )
    { }
}
