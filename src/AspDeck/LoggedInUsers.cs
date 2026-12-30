using System.Collections;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;

namespace AspDeck;

/// <summary>
/// Users of a request, one for each login that identifies them.
/// </summary>
// Inside a Closed, only the login of that Closed counts.
public sealed class LoggedInUsers(ClaimsPrincipal caller, HttpContext request) : IEnumerable<User>
{
    private const int GUID_BYTES = 16;

    /// <summary>
    /// Users the app has logged in.
    /// </summary>
    public LoggedInUsers(HttpContext request) : this(request.User, request)
    { }

    public IEnumerator<User> GetEnumerator() =>
        KnownToLogins(
            caller.Identities,
            EndpointLogins(request)
        ).SelectMany(Users)
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private static ILogin[] EndpointLogins(HttpContext request) =>
        new[] { request.GetEndpoint() }
            .OfType<Endpoint>()
            .SelectMany(endpoint => endpoint.Metadata.OfType<ILogin>())
            .ToArray();

    private static IEnumerable<ClaimsIdentity> KnownToLogins(IEnumerable<ClaimsIdentity> identities, ILogin[] logins) =>
        identities
            .Where(identity => identity.IsAuthenticated)
            .Where(identity =>
                logins.All(login =>
                    login.Knows(
                        new ClaimsPrincipal(identity)
                    )
                )
            );

    private static IEnumerable<User> Users(ClaimsIdentity identity) =>
        FilledClaims(identity, ClaimTypes.NameIdentifier, "sub")
            .Take(1)
            .Select(userKey =>
                new User(
                    StableUserId(
                        IssuerOrLoginName(userKey, identity),
                        userKey.Value
                    ),
                    FirstValue(identity, identity.NameClaimType, "name"),
                    FirstValue(identity, ClaimTypes.Email, "email")
                )
            );

    private static string IssuerOrLoginName(Claim userKey, ClaimsIdentity identity) =>
        userKey.Issuer == ClaimsIdentity.DefaultIssuer ? $"{identity.AuthenticationType}" : userKey.Issuer;

    private static Guid StableUserId(string provider, string key)
    {
        var bytes =
            HMACSHA256.HashData(
                Encoding.UTF8.GetBytes(provider),
                Encoding.UTF8.GetBytes(key)
            )[..GUID_BYTES];
        bytes[6] = (byte)(bytes[6] & 0x0F | 0x80);
        bytes[8] = (byte)(bytes[8] & 0x3F | 0x80);
        return new Guid(bytes, bigEndian: true);
    }

    private static string FirstValue(ClaimsIdentity identity, params string[] names) =>
        FilledClaims(identity, names)
            .Select(claim => claim.Value)
            .FirstOrDefault("");

    private static IEnumerable<Claim> FilledClaims(ClaimsIdentity identity, params string[] names) =>
        names
            .SelectMany(identity.FindAll)
            .Where(claim => claim.Value.Length > 0);
}
