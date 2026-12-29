using System.Net;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Hosting;
using Tonga.Text;

namespace AspDeck.Tests.OpenApi;

/// <summary>
/// Routes that a description names to a caller who may not use them.
/// </summary>
public sealed class DescriptionLeaks(
    IHost app,
    string[] descriptions,
    (string Credentials, string Role)[] callers
) : IAsyncEnumerable<string>
{
    public async IAsyncEnumerator<string> GetAsyncEnumerator(CancellationToken cancellationToken = default)
    {
        foreach (var (credentials, role) in callers)
        {
            using var client = app.GetTestClient();
            client.DefaultRequestHeaders.Add("Authorization", $"Basic {new Base64Encoded(credentials).Str()}");
            client.DefaultRequestHeaders.Add("Role", role);
            var statuses = new Dictionary<string, HttpStatusCode>();
            foreach (var description in descriptions)
                foreach (var path in await Paths(client, description, cancellationToken))
                {
                    if (statuses.ContainsKey(path) is false)
                        statuses[path] = await Status(client, path, cancellationToken);
                    if (statuses[path] != HttpStatusCode.OK)
                        yield return $"{description} names {path} to \"{credentials}\" {role}: {statuses[path]}";
                }
        }
    }

    private static async Task<string[]> Paths(HttpClient client, string description, CancellationToken cancel)
    {
        using var answer = await client.GetAsync(description, cancel);
        return
            answer.StatusCode == HttpStatusCode.OK
                ? new DescribedPaths(
                    await answer.Content.ReadAsStringAsync(cancel)
                ).ToArray()
                : [];
    }

    private static async Task<HttpStatusCode> Status(HttpClient client, string path, CancellationToken cancel)
    {
        using var answer = await client.GetAsync(path, cancel);
        return answer.StatusCode;
    }
}
