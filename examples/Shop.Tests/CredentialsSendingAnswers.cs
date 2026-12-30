using System.Net.Http.Headers;
using System.Text;
using AspDeck.Testing;

namespace Shop.Tests;

/// <summary>
/// Answers to requests with a client id and the example password.
/// </summary>
public sealed class CredentialsSendingAnswers(string clientId, IAnswers inner) : AnswersEnvelope(request =>
    {
        request.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Basic",
                Convert.ToBase64String(
                    Encoding.UTF8.GetBytes($"{clientId}:example-only")
                )
            );
        return inner.Answer(request);
    }
);
