using System.Collections;
using Microsoft.AspNetCore.Authorization;

namespace AspDeck.Route;

/// <summary>
/// Entries in the metadata of an endpoint that say who may use it.
/// </summary>
// An [AllowAnonymous] is none.
public sealed class AccessRules(IEnumerable<object> metadata) : IEnumerable<object>
{
    public IEnumerator<object> GetEnumerator() =>
        metadata
            .OfType<AuthorizationPolicy>()
            .Concat<object>(metadata.OfType<IAuthorizeData>())
            .Concat(metadata.OfType<IAuthorizationRequirementData>())
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
