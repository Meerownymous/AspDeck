using System.Security.Claims;
using AspDeck.Route;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;

namespace AspDeck.Role;

/// <summary>
/// Policy evaluator that adds the roles a function finds to a user if the route needs a role.
/// </summary>
public sealed class RoleAddingPolicyEvaluator(
    Func<User, CancellationToken, Task<string[]>> userAsRoles,
    IPolicyEvaluator inner
) : IPolicyEvaluator
{
    public async Task<AuthenticateResult> AuthenticateAsync(AuthorizationPolicy policy, HttpContext context)
    {
        var login = await inner.AuthenticateAsync(policy, context);
        return
            NeedsRole(policy, context) && login is { Succeeded: true, Ticket: { } ticket }
                ? await AddRoles(ticket, context)
                : login;
    }

    public Task<PolicyAuthorizationResult> AuthorizeAsync(
        AuthorizationPolicy policy,
        AuthenticateResult authenticationResult,
        HttpContext context,
        object? resource
    ) =>
        inner.AuthorizeAsync(policy, authenticationResult, context, resource);

    private static bool NeedsRole(AuthorizationPolicy policy, HttpContext context) =>
        context.GetEndpoint() is { Metadata: var metadata }
        && metadata.GetOrderedMetadata<IAllowAnonymous>().Count == 0
        && (
            metadata
                .GetOrderedMetadata<Opened>()
                .Any(opened => opened.NeedsRole)
            || policy.Requirements
                .OfType<RolesAuthorizationRequirement>()
                .Any()
        );

    private async Task<AuthenticateResult> AddRoles(AuthenticationTicket ticket, HttpContext context)
    {
        context.User =
            new ClaimsPrincipal(
                [
                    .. context.User.Identities,
                    .. await Task.WhenAll(
                        new LoggedInUsers(context)
                            .Take(1)
                            .Select(user => RoleIdentity(user, context.RequestAborted))
                    )
                ]
            );
        return
            AuthenticateResult.Success(
                new AuthenticationTicket(context.User, ticket.Properties, ticket.AuthenticationScheme)
            );
    }

    private async Task<ClaimsIdentity> RoleIdentity(User user, CancellationToken cancel) =>
        new(
            (await userAsRoles(user, cancel))
                .Select(role => new Claim(ClaimTypes.Role, role))
        );
}
