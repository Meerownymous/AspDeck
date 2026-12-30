using System.Net;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Hosting;
using Tonga.Text;

namespace AspDeck.Tests.Route;

/// <summary>
/// Nested routes of an app that let in a caller they should refuse, or refuse one they should let in.
/// </summary>
// The path of each nested route starts with its index, such as /0.
public sealed class NestingMistakes(
    IHost app,
    string[][] nestings,
    (string Credentials, IEnumerable<string> Cookies, bool IsOwnCaller) caller
) : IAsyncEnumerable<string>
{
    public async IAsyncEnumerator<string> GetAsyncEnumerator(CancellationToken cancellationToken = default)
    {
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Add("Cookie", caller.Cookies);
        if (caller.Credentials.Length > 0)
            client.DefaultRequestHeaders.Add("Authorization", $"Basic {new Base64Encoded(caller.Credentials).Str()}");
        foreach (var (index, blocks) in nestings.Index())
        {
            using var response =
                await client.GetAsync(
                    $"/{index}{GroupPath(blocks)}",
                    cancellationToken
                );
            if (response.StatusCode == HttpStatusCode.OK != (caller.IsOwnCaller || IsForEveryone(blocks)))
                yield return $"{new Joined(" > ", blocks).Str()} for \"{caller.Credentials}\": {response.StatusCode}";
        }
    }

    private static string GroupPath(string[] blocks) =>
        new Joined(
            "",
            blocks
                .Where(block => block == "RouteGroup")
                .Select(_ => "/group")
        ).Str();

    private static bool IsForEveryone(string[] blocks) =>
        blocks[^1] == "Get"
        && blocks.Contains("OpenForAdmin") is false
        && blocks
            .SkipWhile(block => block != "Closed")
            .Contains("OpenForEveryone");
}
