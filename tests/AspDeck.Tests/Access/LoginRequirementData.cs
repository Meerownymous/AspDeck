using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;

namespace AspDeck.Tests.Access;

/// <summary>
/// Attribute that asks for a login by a requirement alone.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class LoginRequirementData : Attribute, IAuthorizationRequirementData
{
    public IEnumerable<IAuthorizationRequirement> GetRequirements() => [new DenyAnonymousAuthorizationRequirement()];
}
