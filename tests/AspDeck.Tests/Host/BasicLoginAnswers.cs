using System.Net.Http.Headers;
using System.Text;
using AspDeck.Testing;
using Microsoft.Extensions.Hosting;
using Tonga.Text;

namespace AspDeck.Tests.Host;

/// <summary>
/// Answers of a host to requests with a client id and a secret for Basic authentication.
/// </summary>
public sealed class BasicLoginAnswers(string clientId, string secret, IHost host) : AnswersEnvelope(request =>
    {
        request.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Basic",
                new Base64Encoded(
                    new AsText($"{clientId}:{secret}", Encoding.UTF8)
                ).Str()
            );
        return
            new HostAnswers(host)
                .Answer(request);
    }
);
