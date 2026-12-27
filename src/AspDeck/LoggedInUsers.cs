using System.Collections;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;

namespace AspDeck;

/// <summary>
/// Users of a request, one for each login that has a key for them.
/// </summary>
// In a Closed, only its login counts.
public sealed class LoggedInUsers(HttpContext request) : IEnumerable<User>
{
    private const int GUID_BYTES = 16;

    public IEnumerator<User> GetEnumerator() =>
        Identities(request)
            .SelectMany(Users)
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    // A route may let a second login join, and only the one of its Closed says who the user is.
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
                .Where(identity =>
                    logins.All(login =>
                        login.Knows(
                            new ClaimsPrincipal(identity)
                        )
                    )
                );
    }

    private static IEnumerable<User> Users(ClaimsIdentity identity) =>
        Claims(identity, ClaimTypes.NameIdentifier, "sub")
            .Take(1)
            .Select(userKey =>
                new User(
                    Id(
                        Provider(userKey, identity),
                        userKey.Value
                    ),
                    FirstValue(identity, identity.NameClaimType, "name"),
                    FirstValue(identity, ClaimTypes.Email, "email")
                )
            );

    // A claim without an issuer of its own has the one of .NET, which every login shares.
    private static string Provider(Claim userKey, ClaimsIdentity identity) =>
        userKey.Issuer == ClaimsIdentity.DefaultIssuer ? $"{identity.AuthenticationType}" : userKey.Issuer;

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
