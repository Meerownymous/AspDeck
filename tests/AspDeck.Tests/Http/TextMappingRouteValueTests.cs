using System.Net;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using Xunit;

namespace AspDeck.Tests.Http;

public sealed class TextMappingRouteValueTests
{
    [Fact]
    public async Task ReadsMappedText() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "7"),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Get("/shelves/{shelf}")
                            .Taking(new TextMappingRouteValue<int>("shelf", text => text.TrimStart('S')))
                            .Responding(shelf => shelf, new Ok200())
                    )
                )
            ).Answer("/shelves/S7")
        );

    [Fact]
    public async Task MapsUnchangedTextOfEnum() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "\"Orange\""),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Get("/cups/{value}")
                            .Taking(new TextMappingRouteValue<Color>("value", text => text.TrimStart('S')))
                            .Responding(color => $"{color}", new Ok200())
                    )
                )
            ).Answer("/cups/SOrange")
        );

    [Fact]
    public async Task RefusesMissingText() =>
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new Get("/shelves/{shelf?}")
                                .Taking(new TextMappingRouteValue<string>("shelf", text => $"S{text}"))
                                .Responding(shelf => shelf, new Ok200())
                        )
                    )
                ).Answer("/shelves")
            ).Status
        );
}
