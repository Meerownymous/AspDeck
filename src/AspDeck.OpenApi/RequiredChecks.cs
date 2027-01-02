using System.Collections;
using AspDeck.Login;
using AspDeck.Route;
using Microsoft.AspNetCore.Authorization;

namespace AspDeck.OpenApi;

/// <summary>
/// Checks that each caller of a route has to pass, each with the login that identifies the caller.
/// </summary>
public sealed class RequiredChecks(
    IEnumerable<object> metadata,
    params AuthorizationPolicy[] fallbackPolicies
) : IEnumerable<(object Check, object Login)>
{
    public IEnumerator<(object Check, object Login)> GetEnumerator() =>
        Checks()
            .Select(check =>
                (
                    check,
                    metadata
                        .OfType<ILogin>()
                        .LastOrDefault<object>(typeof(AppSchemes))
                )
            ).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private IEnumerable<object> Checks() =>
        metadata
            .OfType<IAllowAnonymous>()
            .Any()
                ? []
                : Logins()
                    .Concat(metadata.OfType<IAccess>())
                    .Concat(OwnRules());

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
