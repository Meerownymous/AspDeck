using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace AspDeck.Tests.Access;

/// <summary>
/// Policy provider that asks for a role and a BasicAuth by default.
/// </summary>
public sealed class RoleRequiringPolicyProvider(string role) : DefaultAuthorizationPolicyProvider(
    Options.Create(
        new AuthorizationOptions
        {
            DefaultPolicy =
                new AuthorizationPolicyBuilder("BasicAuth")
                    .RequireRole(role)
                    .Build()
        }
    )
);
