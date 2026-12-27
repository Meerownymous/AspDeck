using System.Collections;
using Microsoft.AspNetCore.Authorization;

namespace AspDeck.Route;

/// <summary>
/// Metadata of an endpoint that says who may use it.
/// </summary>
// An [AllowAnonymous] does not count.
public sealed class AuthorizationMetadata(IEnumerable<object> metadata) : IEnumerable<object>
{
    public IEnumerator<object> GetEnumerator() =>
        metadata
            .OfType<AuthorizationPolicy>()
            .Concat<object>(metadata.OfType<IAuthorizeData>())
            .Concat(metadata.OfType<IAuthorizationRequirementData>())
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
