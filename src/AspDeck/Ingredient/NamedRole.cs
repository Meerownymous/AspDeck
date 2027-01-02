using System.Runtime.CompilerServices;
using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that gives a role to the user with the given name.
/// </summary>
// Upper and lower case count. The name has to be the one the app itself knows the user by, such as the client id of a
// BasicAuthLogin. A name from a provider, where people may choose it, gets no role. The app doesn't start if the name is
// empty, and the exception shows the source of the name.
public sealed class NamedRole(
    string role,
    string userName,
    [CallerArgumentExpression(nameof(userName))] string source = ""
) : IngredientEnvelope(
    new JoinedIngredient(
        new AsIngredient(_ => RefuseEmpty(role, userName, source)),
        new RoleAddingIngredient(request =>
            Task.FromResult<string[]>(IsNamed(userName, request) ? [role] : [])
        )
    )
)
{
    private static void RefuseEmpty(string role, string userName, string source)
    {
        if (string.IsNullOrWhiteSpace(userName))
            throw new InvalidOperationException($"The user name {OneLine(source)} for the role \"{role}\" is empty.");
    }

    private static string OneLine(string code) => Regex.Replace(code, @"\s*\n\s*", "");

    private static bool IsNamed(string userName, HttpContext request) =>
        request.User.Identities
            .SelectMany(identity =>
                new LoggedInUsers(new ClaimsPrincipal(identity), request)
                    .Select(user => user.Name == userName && IsKeyOfApp(userName, identity))
            ).Take(1)
            .Any(named => named);

    private static bool IsKeyOfApp(string userName, ClaimsIdentity identity) =>
        identity.HasClaim(claim =>
            claim.Type is ClaimTypes.NameIdentifier or "sub"
            && claim.Value == userName
            && IsFromApp(claim.Issuer)
        );

    private static bool IsFromApp(string issuer) =>
        issuer == ClaimsIdentity.DefaultIssuer || issuer.StartsWith("AspDeck.", StringComparison.Ordinal);
}
