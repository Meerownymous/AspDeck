using System.Collections;
using AspDeck.Route;
using Microsoft.AspNetCore.Authorization;

namespace AspDeck.OpenApi;

/// <summary>
/// Checks that each caller of a route has passed.
/// </summary>
// The fallback policies count for a route that names no rule at all.
public sealed class PassedChecks(
    IEnumerable<object> metadata,
    params AuthorizationPolicy[] fallbackPolicies
) : IEnumerable<object>
{
    public IEnumerator<object> GetEnumerator() =>
        (
            metadata
                .OfType<IAllowAnonymous>()
                .Any()
                    ? []
                    : Logins()
                        .Concat(metadata.OfType<IAccess>())
                        .Concat(OwnRules())
        ).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private IEnumerable<object> Logins() =>
        metadata
            .OfType<Opened>()
            .Select(opened => opened.NeedsLogin)
            .LastOrDefault(true)
                ? metadata.OfType<ILogin>()
                : [];

    private IEnumerable<object> OwnRules() =>
        new AuthorizationMetadata(metadata)
            .Any()
                ? new AuthorizationMetadata(metadata)
                    .Except(
                        metadata
                            .OfType<CallerPolicy>()
                            .Select(added => added.Policy)
                    )
                : fallbackPolicies;
}
