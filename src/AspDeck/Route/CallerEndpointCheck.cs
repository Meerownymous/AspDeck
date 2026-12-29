using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;

namespace AspDeck.Route;

/// <summary>
/// Check that lets in callers of the given schemes if a function allows them.
/// </summary>
// ASP.NET can skip its authorization. The second function then decides, and a caller it refuses gets an exception.
public sealed class CallerEndpointCheck(
    IEnumerable<string> schemes,
    Func<ClaimsPrincipal, CancellationToken, Task<bool>> allows,
    Func<ClaimsPrincipal, CancellationToken, Task<bool>> allowsUnchecked
) : EndpointCheckEnvelope(endpoint =>
    {
        var passedKey = new object();
        var policy =
            new AuthorizationPolicyBuilder([.. schemes])
                .RequireAssertion(async context =>
                    {
#pragma warning disable SNIP1022_ClassQuestion
                        var isAllowed =
                            await allows(
                                context.User,
                                context.Resource is HttpContext { RequestAborted: var cancel }
                                    ? cancel
                                    : CancellationToken.None
                            );
                        if (isAllowed && context.Resource is HttpContext request)
#pragma warning restore SNIP1022_ClassQuestion
                            request.Items[passedKey] = true;
                        return isAllowed;
                    }
                ).Build();
        endpoint.Metadata.Add(policy);
        endpoint.Metadata.Add(new CallerPolicy(policy));
        if (endpoint.RequestDelegate is { } answer)
        {
            endpoint.RequestDelegate = async request =>
            {
                if (
                    request.Items.ContainsKey(passedKey) is false
                    && await allowsUnchecked(request.User, request.RequestAborted) is false
                )
                    throw new InvalidOperationException(
                        $"The route {endpoint.DisplayName} stays closed, for ASP.NET skipped the check of its caller. "
                        + "Remove what skips it, such as a ShortCircuit, an AllowAnonymous or the switch "
                        + "SuppressUseHttpContextAsAuthorizationResource."
                    );
                await answer(request);
            };
        }
    }
);
