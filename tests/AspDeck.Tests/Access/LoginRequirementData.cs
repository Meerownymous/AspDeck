using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;

namespace AspDeck.Tests.Access;

/// <summary>
/// Attribute that requires a login using only a requirement.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class LoginRequirementData : Attribute, IAuthorizationRequirementData
{
    public IEnumerable<IAuthorizationRequirement> GetRequirements() => [new DenyAnonymousAuthorizationRequirement()];
}
