using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AspDeck.Host;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using Microsoft.AspNetCore.Http;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace AspDeck.Tests.OpenId;

/// <summary>
/// OpenID Connect provider that logs everyone in as the same user, with the roles in the given claim.
/// </summary>
// The cookie "session" represents the provider's own session, which ends when a logout request brings a valid ID token. The
// provider is at https://provider.example, and its client is shop with the secret "green tea".
public sealed class ProviderApp(string userName, string rolesClaim, string[] roles) : HostEnvelope(
    () =>
    {
        var key = new RsaSecurityKey(RsaKey()) { KeyId = "provider" };
        return
            new TestedApp(
                new Routes(
                    new Get("/.well-known/openid-configuration", () =>
                        new Dictionary<string, string>
                        {
                            ["issuer"] = ISSUER,
                            ["authorization_endpoint"] = $"{ISSUER}/authorize",
                            ["token_endpoint"] = $"{ISSUER}/token",
                            ["jwks_uri"] = $"{ISSUER}/keys",
                            ["end_session_endpoint"] = $"{ISSUER}/end"
                        }
                    ),
                    new Get("/keys", () =>
                        new
                        {
                            keys = new[] { PublicKey(key) }
                        }
                    ),
                    new Get("/authorize", (HttpRequest request) => LoginAnswer(request.HttpContext.Response, request.Query)),
                    new Get("/end", (HttpRequest request) =>
                        LogoutAnswer(request.HttpContext.Response, request.Query, key)
                    ),
                    new Post("/token", async (HttpRequest request) =>
                        Token(await request.ReadFormAsync(), key, userName, rolesClaim, roles)
                    )
                )
            );
    }
)
{
    private const string ISSUER = "https://provider.example";

    /// <summary>
    /// Provider that sends the given roles in the claim "roles".
    /// </summary>
    public ProviderApp(string userName, params string[] roles) : this(userName, "roles", roles)
    { }

    private sealed record Code(string Nonce, string Challenge, string RedirectUri);

    private static RSA RsaKey() => RSA.Create(2048);

    private static Dictionary<string, string> PublicKey(RsaSecurityKey key)
    {
        var numbers = key.Rsa.ExportParameters(includePrivateParameters: false);
        return
            new Dictionary<string, string>
            {
                ["kty"] = "RSA",
                ["use"] = "sig",
                ["kid"] = key.KeyId,
                ["n"] = Base64UrlEncoder.Encode(numbers.Modulus),
                ["e"] = Base64UrlEncoder.Encode(numbers.Exponent)
            };
    }

    private static IResult LoginAnswer(HttpResponse response, IQueryCollection query)
    {
        var form = $"state={Uri.EscapeDataString($"{query["state"]}")}&code={EncodedCode(query)}";
        response.Cookies.Append("session", "open");
        var isPosted = query["response_mode"] == "form_post";
        response.Headers.Location = isPosted ? $"{query["redirect_uri"]}" : $"{query["redirect_uri"]}?{form}";
        return
            isPosted
                ? Results.Text(form, "application/x-www-form-urlencoded")
                : Results.StatusCode(StatusCodes.Status302Found);
    }

    private static async Task<IResult> LogoutAnswer(HttpResponse response, IQueryCollection query, SecurityKey key)
    {
        var token =
            await new JsonWebTokenHandler()
                .ValidateTokenAsync(
                    $"{query["id_token_hint"]}",
                    new TokenValidationParameters
                    {
                        ValidIssuer = ISSUER,
                        ValidAudience = "shop",
                        IssuerSigningKey = key
                    }
                );
        if (token.IsValid)
            response.Cookies.Delete("session");
        return
            token.IsValid
                ? Results.Redirect($"{query["post_logout_redirect_uri"]}?state={Uri.EscapeDataString($"{query["state"]}")}")
                : Results.Text("Do you want to log out?");
    }

    private static string EncodedCode(IQueryCollection query) =>
        Base64UrlEncoder.Encode(
            JsonSerializer.Serialize(
                new Code($"{query["nonce"]}", $"{query["code_challenge"]}", $"{query["redirect_uri"]}")
            )
        );

    private static IResult Token(
        IFormCollection form,
        SecurityKey key,
        string userName,
        string rolesClaim,
        string[] roles
    ) =>
        new[]
            {
                JsonSerializer.Deserialize<Code>(
                    Base64UrlEncoder.Decode(form["code"])
                )
            }.OfType<Code>()
            .Where(code => IsFromClient(form, code))
            .Select(code =>
                Results.Json(
                    new Dictionary<string, string>
                    {
                        ["token_type"] = "Bearer",
                        ["access_token"] = "unused",
                        ["id_token"] = IdToken(code, key, userName, rolesClaim, roles)
                    }
                )
            ).FirstOrDefault(
                Results.Json(new Dictionary<string, string> { ["error"] = "invalid_client" }, statusCode: 400)
            );

    private static bool IsFromClient(IFormCollection form, Code code) =>
        form["client_id"] == "shop"
        && form["client_secret"] == "green tea"
        && form["redirect_uri"] == code.RedirectUri
        && code.Challenge == Base64UrlEncoder.Encode(
            SHA256.HashData(
                Encoding.ASCII.GetBytes($"{form["code_verifier"]}")
            )
        );

    private static string IdToken(Code code, SecurityKey key, string userName, string rolesClaim, string[] roles) =>
        new JsonWebTokenHandler()
            .CreateToken(
                new SecurityTokenDescriptor
                {
                    Issuer = ISSUER,
                    Audience = "shop",
                    Claims =
                        new Dictionary<string, object>
                        {
                            ["sub"] = userName,
                            ["name"] = userName,
                            ["email"] = $"{userName}@shop.example",
                            [rolesClaim] = roles,
                            ["nonce"] = code.Nonce
                        },
                    SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.RsaSha256)
                }
            );
}
