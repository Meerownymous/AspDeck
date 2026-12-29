using AspDeck.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Hosting;

namespace AspDeck.Tests.Host;

/// <summary>
/// Answers with the header Cache-Control in place of the body.
/// </summary>
public sealed class CacheTellingAnswers(IHost host) : AnswersEnvelope(async request =>
    {
        await host.StartAsync();
        using var client = host.GetTestClient();
        using var response = await client.SendAsync(request);
        return new Answer(response.StatusCode, $"{response.Headers.CacheControl}");
    }
);
