using AspDeck.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Hosting;

namespace AspDeck.Tests.Host;

/// <summary>
/// Answers to requests that send the cookie from /cookie.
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
            var body = await response.Content.ReadAsStringAsync();
            await host.StopAsync();
            return new Answer(response.StatusCode, body);
        }
    }
);
