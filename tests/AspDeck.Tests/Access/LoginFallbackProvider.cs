using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace AspDeck.Tests.Access;

/// <summary>
/// Policy provider that asks for a login on each route without a rule.
/// </summary>
public sealed class LoginFallbackProvider(IOptions<AuthorizationOptions> options) : IAuthorizationPolicyProvider
{
    private readonly DefaultAuthorizationPolicyProvider inner = new(options);

    public Task<AuthorizationPolicy> GetDefaultPolicyAsync() => inner.GetDefaultPolicyAsync();

    public async Task<AuthorizationPolicy?> GetFallbackPolicyAsync() => await inner.GetDefaultPolicyAsync();

    public Task<AuthorizationPolicy?> GetPolicyAsync(string policyName) => inner.GetPolicyAsync(policyName);
}
