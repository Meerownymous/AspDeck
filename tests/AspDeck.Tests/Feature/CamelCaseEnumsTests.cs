using System.Net;
using System.Net.Http.Headers;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.OpenApi;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Host;
using AspDeck.Tests.Route;
using Xunit;

namespace AspDeck.Tests.Feature;

public sealed class CamelCaseEnumsTests
{
    [Theory]
    [InlineData("\"extraLarge\"", HttpStatusCode.OK, "\"extraLarge\"")]
    [InlineData("\"ExtraLarge\"", HttpStatusCode.OK, "\"extraLarge\"")]
    [InlineData("\"extra_large\"", HttpStatusCode.BadRequest, "")]
    [InlineData("2", HttpStatusCode.BadRequest, "")]
    public async Task ReadAndWriteName(string size, HttpStatusCode status, string expected)
    {
        var answer =
            await new HostAnswers(
                new PostApp(
                    (Dictionary<string, CupSize> sizes) => sizes["cup"],
                    new JsonRules(new CamelCaseEnums())
                )
            ).Answer(
                new HttpRequestMessage(HttpMethod.Post, "/drinks")
                {
                    Content =
                        new StringContent(
                            $$"""{"cup":{{size}}}""",
                            new MediaTypeHeaderValue("application/json")
                        )
                }
            );
        Assert.Equal(
            (status, expected),
            (answer.Status, status == HttpStatusCode.OK ? answer.Body : "")
        );
    }

    [Fact]
    public async Task ListsNamesInDescription() =>
        Assert.Equal(
            """["small","large","extraLarge"]""",
            (
                await new JsonPartAnswers(
                    new HostAnswers(
                        new TestedApp(
                            new JsonRules(new CamelCaseEnums()),
                            new Routes(
                                new OpenApiRoute(),
                                new Post("/cups", (Cup cup) => $"{cup}")
                            )
                        )
                    ),
                    "components",
                    "schemas",
                    "CupSize",
                    "enum"
                ).Answer("/openapi.json")
            ).Body
        );
}
