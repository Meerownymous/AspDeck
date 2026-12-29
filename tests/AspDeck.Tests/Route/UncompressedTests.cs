using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Host;
using Microsoft.AspNetCore.Builder;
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
    public async Task LeavesAnswersOfItsRoutesPlain(string scheme, string path, string text)
    {
        using var app =
            new TestedApp(
                new ResponseCompression()
                    .AlsoOverHttps(),
                new OnError(exception => Results.Text(exception.Message)),
                new Routes(
                    new Uncompressed(
                        new Get("/token", () => "secret"),
                        new Get("/failing", string () => throw new InvalidOperationException("No secret"))
                    ),
                    new Get("/orders", () => "Green tea")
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

    [Fact]
    public async Task StaysPlainIfMiddlewareOfAppAnswersException()
    {
        using var app =
            new TestedApp(
                new ResponseCompression(),
                new AsIngredient(
                    Place.BeforeRoute,
                    app =>
                        app.UseExceptionHandler(errors =>
                            errors.Run(request =>
                                Results.Text("No secret")
                                    .ExecuteAsync(request)
                            )
                        )
                ),
                new Routes(
                    new Uncompressed(
                        new Get("/failing", string () => throw new InvalidOperationException("Tea"))
                    )
                )
            );
        await app.StartAsync();

        Assert.Equal(
            "plain: No secret",
            (
                await new EncodingTellingAnswers("br", app)
                    .Answer("/failing")
            ).Body
        );
    }
}
