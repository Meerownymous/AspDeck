using Microsoft.AspNetCore.Authorization;

namespace AspDeck.Route;

/// <summary>
/// Change that marks the policy of an endpoint with a <see cref="CallerPolicy"/>.
/// </summary>
public sealed class PolicyMarkingEndpointChange(IEndpointChange inner) : EndpointChangeEnvelope(endpoint =>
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
