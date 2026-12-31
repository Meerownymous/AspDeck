using System.Net.Http.Headers;
using AspDeck.Testing;
using Microsoft.Extensions.Hosting;

namespace AspDeck.Tests.Host;

/// <summary>
/// Answers to requests that send an API key as a Bearer token.
/// </summary>
public sealed class KeySendingAnswers(string key, IHost host) : AnswersEnvelope(request =>
    {
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        return
            new HostAnswers(host)
                .Answer(request);
    }
);
