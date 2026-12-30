using AspDeck.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Hosting;

namespace AspDeck.Tests.Host;

/// <summary>
/// Answers that a browser would show to a page from the given origin.
/// </summary>
// Before each request it asks the app for permission, as a browser does, and it throws if a browser would block the answer.
public sealed class CorsCheckingAnswers(string origin, IHost host) : AnswersEnvelope(async request =>
    {
        using (host)
        {
            await host.StartAsync();
            using var client = host.GetTestClient();
            using var question = Question(origin, request);
            using var permission = await client.SendAsync(question);
            ThrowIfBlocked(
                Allows(permission, origin, request),
                permission
            );
            request.Headers.Add("Origin", origin);
            using var response = await client.SendAsync(request);
            ThrowIfBlocked(
                AllowsPage(response, origin),
                response
            );
            var body = await response.Content.ReadAsStringAsync();
            await host.StopAsync();
            return new Answer(response.StatusCode, body);
        }
    }
)
{
    private static HttpRequestMessage Question(string origin, HttpRequestMessage request)
    {
        var question =
            new HttpRequestMessage(HttpMethod.Options, request.RequestUri)
            {
                Headers = { { "Origin", origin }, { "Access-Control-Request-Method", request.Method.Method } }
            };
        if (HeaderNames(request).Length > 0)
            question.Headers.Add(
                "Access-Control-Request-Headers",
                string.Join(
                    ",",
                    HeaderNames(request)
                )
            );
        return question;
    }

    private static string[] HeaderNames(HttpRequestMessage request) =>
        request.Headers
            .Concat(
                new[] { request.Content }
                    .OfType<HttpContent>()
                    .SelectMany(content => content.Headers)
            ).Select(header => header.Key.ToLowerInvariant())
            .Where(name => name.StartsWith("sec-") is false && name != "content-length")
            .Order()
            .ToArray();

    private static bool Allows(HttpResponseMessage permission, string origin, HttpRequestMessage request) =>
        permission.IsSuccessStatusCode
        && AllowsPage(permission, origin)
        && HeaderValues(permission, "Access-Control-Allow-Methods")
            .Contains(request.Method.Method)
        && HeaderNames(request)
            .Except(
                HeaderValues(permission, "Access-Control-Allow-Headers")
            ).Any() is false;

    private static bool AllowsPage(HttpResponseMessage response, string origin) =>
        HeaderValues(response, "Access-Control-Allow-Origin")
            .SequenceEqual([origin])
        && HeaderValues(response, "Access-Control-Allow-Credentials")
            .SequenceEqual(["true"]);

    private static string[] HeaderValues(HttpResponseMessage response, string header) =>
        response.Headers
            .Where(sent => sent.Key == header)
            .SelectMany(sent => sent.Value)
            .SelectMany(value => value.Split(','))
            .Select(value => value.Trim())
            .ToArray();

    private static void ThrowIfBlocked(bool allowed, HttpResponseMessage response)
    {
        if (allowed is false)
            throw new HttpRequestException($"A browser blocks this answer: {response}");
    }
}
