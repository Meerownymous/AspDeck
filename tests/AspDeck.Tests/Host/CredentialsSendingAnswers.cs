using System.Net.Http.Headers;
using AspDeck.Testing;
using Microsoft.Extensions.Hosting;
using Tonga.Text;

namespace AspDeck.Tests.Host;

/// <summary>
/// Answers to requests that send a client id and a secret with Basic authentication.
/// </summary>
public sealed class CredentialsSendingAnswers(string clientId, string secret, IAnswers inner) : AnswersEnvelope(request =>
    {
        request.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Basic",
                new Base64Encoded($"{clientId}:{secret}")
                    .Str()
            );
        return inner.Answer(request);
    }
)
{
    /// <summary>
    /// Answers of a host that runs in memory.
    /// </summary>
    public CredentialsSendingAnswers(string clientId, string secret, IHost host) : this(
        clientId,
        secret,
        new HostAnswers(host)
    )
    { }
}
