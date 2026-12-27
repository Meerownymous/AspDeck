using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace AspDeck.Route;

/// <summary>
/// Smarts for an endpoint that is being built.
/// </summary>
public static class EndpointSmarts
{
    /// <summary>
    /// Lets in the callers of these schemes that the function allows.
    /// </summary>
    // The endpoint checks once more that the function was asked, for ASP.NET can skip its authorization.
    public static void LetIn(
        this EndpointBuilder endpoint,
        IEnumerable<string> schemes,
        Func<ClaimsPrincipal, Task<bool>> allows
    )
    {
        var passed = new object();
        endpoint.Metadata.Add(
            new AuthorizationPolicyBuilder([.. schemes])
                .RequireAssertion(async context =>
                    {
                        var isAllowed = await allows(context.User);
                        // ASP.NET hands over the request as an object.
#pragma warning disable STRICT1022
                        if (isAllowed && context.Resource is HttpContext request)
#pragma warning restore STRICT1022
                            request.Items[passed] = true;
                        return isAllowed;
                    }
                ).Build()
        );
        if (endpoint.RequestDelegate is { } answer)
        {
            endpoint.RequestDelegate = request =>
                request.Items.ContainsKey(passed)
                    ? answer(request)
                    : throw new InvalidOperationException(
                        $"The route {endpoint.DisplayName} stays closed, for ASP.NET skipped the check of its caller. "
                        + "Remove what skips it, such as a ShortCircuit or an AllowAnonymous."
                    );
        }
    }
}
