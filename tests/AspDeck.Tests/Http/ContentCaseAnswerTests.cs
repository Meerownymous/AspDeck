using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Eluvion;
using Microsoft.AspNetCore.TestHost;
using Xunit;

namespace AspDeck.Tests.Http;

public sealed class ContentCaseAnswerTests
{
    [Theory]
    [InlineData("text", "409 text/plain; charset=utf-8 Shipped")]
    [InlineData("empty", "409  ")]
    [InlineData("record", "409 application/json; charset=utf-8 {\"item\":\"Green tea\"}")]
    public async Task SendsTextOrJson(string name, string expected)
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Get("/text")
                        .Taking()
                        .Responding(() => "Shipped", new ContentCaseAnswer(409)),
                    new Get("/empty")
                        .Taking()
                        .Responding(() => "", new ContentCaseAnswer(409)),
                    new Get("/record")
                        .Taking()
                        .Responding(() => new SoldOut("Green tea"), new ContentCaseAnswer(409))
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response = await client.GetAsync($"/{name}");

        Assert.Equal(
            expected,
            $"{(int)response.StatusCode} {response.Content.Headers.ContentType} {await response.Content.ReadAsStringAsync()}"
        );
    }
}
