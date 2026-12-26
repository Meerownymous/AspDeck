using AspDeck.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Hosting;

namespace AspDeck.Tests.Host;

/// <summary>
/// Answers of a host in memory to requests with the cookie it hands out at /cookie.
/// </summary>
public sealed class CookieSendingAnswers(IHost host) : AnswersEnvelope(async request =>
    {
        using (host)
        {
            await host.StartAsync();
            using var client = host.GetTestClient();
            using var signedIn = await client.GetAsync("/cookie");
            request.Headers.Add(
                "Cookie",
                signedIn.Headers.GetValues("Set-Cookie")
            );
            using var response = await client.SendAsync(request);
            return new Answer(response.StatusCode, await response.Content.ReadAsStringAsync());
        }
    }
);
