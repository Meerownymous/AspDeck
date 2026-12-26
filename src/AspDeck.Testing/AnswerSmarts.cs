using Microsoft.Extensions.Hosting;

namespace AspDeck.Testing;

/// <summary>
/// Smarts that ask a host in memory for one answer.
/// </summary>
public static class AnswerSmarts
{
    /// <summary>
    /// Answer to a GET request.
    /// </summary>
    // The host starts and is disposed afterwards, so a second request fails.
    public static Task<Answer> Answer(this IHost host, string path) =>
        host.Answer(new HttpRequestMessage(HttpMethod.Get, path));

    /// <summary>
    /// Answer to the given request.
    /// </summary>
    // The host starts and is disposed afterwards, so a second request fails.
    public static Task<Answer> Answer(this IHost host, HttpRequestMessage request) =>
        new HostAnswers(host)
            .Answer(request);
}
