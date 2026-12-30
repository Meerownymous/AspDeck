using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace AspDeck.Tests.Access;

/// <summary>
/// Policy provider that returns the default policy after a short delay.
/// </summary>
public sealed class LatePolicyProvider(IOptions<AuthorizationOptions> options) : IAuthorizationPolicyProvider
{
    private readonly DefaultAuthorizationPolicyProvider inner = new(options);

    public async Task<AuthorizationPolicy> GetDefaultPolicyAsync()
    {
        await Task.Delay(100);
        return await inner.GetDefaultPolicyAsync();
    }

    public Task<AuthorizationPolicy?> GetFallbackPolicyAsync() => inner.GetFallbackPolicyAsync();

    public Task<AuthorizationPolicy?> GetPolicyAsync(string policyName) => inner.GetPolicyAsync(policyName);
}
