using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;

namespace AspDeck.Route;

/// <summary>
/// Change that makes an endpoint let in callers with the given login schemes if a function allows them.
/// </summary>
// ASP.NET can skip its authorization. In that case the second function decides, and the request throws if it refuses the
// caller.
public sealed class CallerCheckingEndpointChange(
    IEnumerable<string> schemes,
    Func<ClaimsPrincipal, CancellationToken, Task<bool>> allows,
    Func<ClaimsPrincipal, CancellationToken, Task<bool>> allowsUnchecked
) : EndpointChangeEnvelope(endpoint =>
    {
        var passedKey = new object();
        endpoint.Metadata.Add(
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
                ).Build()
        );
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
