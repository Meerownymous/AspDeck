using AspDeck.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Hosting;

namespace AspDeck.Tests.Host;

/// <summary>
/// Answers of a running host.
/// </summary>
public sealed class RunningAnswers(IHost host) : AnswersEnvelope(async request =>
    {
        using var client = host.GetTestClient();
        using var response = await client.SendAsync(request);
        return new Answer(response.StatusCode, await response.Content.ReadAsStringAsync());
    }
);
