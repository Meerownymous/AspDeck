using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Hosting;

namespace AspDeck.Testing;

/// <summary>
/// Answers of a host that runs in memory.
/// </summary>
// It starts the host for one request and disposes it afterwards, so a second request fails.
public sealed class HostAnswers(IHost host) : AnswersEnvelope(async request =>
    {
        using (host)
        {
            await host.StartAsync();
            using var client = host.GetTestClient();
            using var response = await client.SendAsync(request);
            var body = await response.Content.ReadAsStringAsync();
            // A background service of the app ends its work here.
            await host.StopAsync();
            return new Answer(response.StatusCode, body);
        }
    }
);
