using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Host;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace AspDeck.Tests.Route;

public sealed class UncompressedTests
{
    [Theory]
    [InlineData("http", "/token", "plain: secret")]
    [InlineData("https", "/token", "plain: secret")]
    [InlineData("https", "/failing", "plain: No secret")]
    [InlineData("https", "/orders", "br: Green tea")]
    [InlineData("https", "/broken", "br: No tea")]
    public async Task LeavesAnswersOfItsRoutesPlain(string scheme, string path, string text)
    {
        using var app =
            new TestedApp(
                new ResponseCompression(),
                new OnError(exception => Results.Text(exception.Message)),
                new Routes(
                    new Uncompressed(
                        new Get("/token", () => "secret"),
                        new Get("/failing", string () => throw new InvalidOperationException("No secret"))
                    ),
                    new Get("/orders", () => "Green tea"),
                    new Get("/broken", string () => throw new InvalidOperationException("No tea"))
                )
            );
        await app.StartAsync();

        Assert.Equal(
            text,
            (
                await new EncodingTellingAnswers("br", app)
                    .Answer($"{scheme}://shop.example{path}")
            ).Body
        );
    }
}
