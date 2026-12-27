using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;

namespace AspDeck;

/// <summary>
/// Smarts for the user of a request.
/// </summary>
public static class UserSmarts
{
    private const int GUID_BYTES = 16;

    /// <summary>
    /// User who sent the request, or an exception without one.
    /// </summary>
    public static User LoggedInUser(this HttpContext request)
    {
        var users =
            Identities(request)
                .SelectMany(Users)
                .Take(1)
                .ToArray();
        return
            users.Length > 0
                ? users[0]
                : throw new InvalidOperationException(
                    $"The request to {request.Request.Path} has no user. "
                    + "Its login has to bring a claim NameIdentifier or \"sub\"."
                );
    }

    // A rule of a route may let a second login join, and the one of the Closed says who the user is.
    private static IEnumerable<ClaimsIdentity> Identities(HttpContext request)
    {
        var logins =
            new[] { request.GetEndpoint() }
                .OfType<Endpoint>()
                .SelectMany(endpoint => endpoint.Metadata.OfType<ILogin>())
                .ToArray();
        return
            request.User.Identities
                .Where(identity => identity.IsAuthenticated)
                .OrderByDescending(identity =>
                    logins.Any(login =>
                        login.Knows(
                            new ClaimsPrincipal(identity)
                        )
                    )
                );
    }

    private static IEnumerable<User> Users(ClaimsIdentity identity) =>
        Claims(identity, ClaimTypes.NameIdentifier, "sub")
            .Select(key =>
                new User(
                    Id(
                        Provider(key, identity),
                        key.Value
                    ),
                    FirstValue(identity, identity.NameClaimType, "name"),
                    FirstValue(identity, ClaimTypes.Email, "email")
                )
            );

    // A claim without an issuer of its own has the one of .NET, which every login shares.
    private static string Provider(Claim key, ClaimsIdentity identity) =>
        key.Issuer == ClaimsIdentity.DefaultIssuer ? $"{identity.AuthenticationType}" : key.Issuer;

    // Apps store these ids, so this computation never changes.
    private static Guid Id(string provider, string key)
    {
        var bytes =
            HMACSHA256.HashData(
                Encoding.UTF8.GetBytes(provider),
                Encoding.UTF8.GetBytes(key)
            )[..GUID_BYTES];
        // RFC 9562 marks a UUID with a computation of its own as version 8.
        bytes[6] = (byte)(bytes[6] & 0x0F | 0x80);
        bytes[8] = (byte)(bytes[8] & 0x3F | 0x80);
        return new Guid(bytes, bigEndian: true);
    }

    private static string FirstValue(ClaimsIdentity identity, params string[] names) =>
        Claims(identity, names)
            .Select(claim => claim.Value)
            .FirstOrDefault("");

    // .NET has long names for claims, and OpenID Connect has short ones.
    private static IEnumerable<Claim> Claims(ClaimsIdentity identity, params string[] names) =>
        names
            .SelectMany(identity.FindAll)
            .Where(claim => claim.Value.Length > 0);
}
