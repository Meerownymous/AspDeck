using System.Text;
using AspDeck.Setting;

namespace AspDeck.Login;

/// <summary>
/// Login for one client that sends its API key as a Bearer token.
/// </summary>
// The key is the setting with the name of the client.
public sealed class ApiKeyLogin(string clientName, ISettings keys) : LoginEnvelope(
    new AuthorizationHeaderLogin(
        $"{nameof(ApiKeyLogin)}-{clientName.Replace(' ', '-')} {Guid.NewGuid()}",
        new AuthorizationHeaderLogin.HttpScheme("Bearer", "Bearer", "The API key is wrong."),
        key => Encoding.UTF8.GetBytes(key),
        () =>
            new AuthorizationHeaderLogin.Client(
                clientName,
                ISSUER_IN_STORED_IDS,
                Encoding.UTF8.GetBytes(
                    SendableKey(
                        clientName,
                        new NonEmptySettings(nameof(ApiKeyLogin), keys)
                            .Value(clientName)
                    )
                )
            )
    )
)
{
    private const string ISSUER_IN_STORED_IDS = "AspDeck.ApiKey";

    private static string SendableKey(string clientName, string key) =>
        key == key.Trim()
            ? key
            : throw new InvalidOperationException(
                $"The setting \"{clientName}\" of the ApiKeyLogin begins or ends with whitespace, which gets lost in a request."
            );
}
