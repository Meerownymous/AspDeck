using Microsoft.AspNetCore.Authorization;

namespace AspDeck.Route;

/// <summary>
/// Check that marks its policy with a <see cref="CallerPolicy"/>.
/// </summary>
public sealed class PolicyMarkingEndpointCheck(IEndpointCheck inner) : EndpointCheckEnvelope(endpoint =>
    {
        inner.AddTo(endpoint);
        endpoint.Metadata.Add(
            new CallerPolicy(
                endpoint.Metadata
                    .OfType<AuthorizationPolicy>()
                    .Last()
            )
        );
    }
);
