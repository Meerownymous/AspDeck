using System.Net;
using AspDeck.Feature;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Http;
using Tonga.Text;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class NullItemTests
{
    [Theory]
    [InlineData("""{"names":["Tea",null]}""", "names[1]")]
    [InlineData("""{"goods":[null]}""", "goods[0]")]
    [InlineData("""{"goods":[{"parts":["Lid"]},{"parts":[null]}]}""", "goods[1].parts[0]")]
    [InlineData("""{"labels":{"top":"Tea","side":null}}""", "labels.side")]
    [InlineData("""{"shelves":{"top":null}}""", "shelves.top")]
    [InlineData("""{"shelves":{"top":["Tea",null]}}""", "shelves.top[1]")]
    [InlineData("""{"rows":[["Tea"],null]}""", "rows[1]")]
    [InlineData("""{"rows":[["Tea"],["Milk",null]]}""", "rows[1][1]")]
    [InlineData("""{"counts":[1,null]}""", "counts[1]")]
    [InlineData("""{"tags":[null]}""", "tags[0]")]
    [InlineData("""{"groups":[[[]],[null]]}""", "groups[1][0]")]
    [InlineData("""{"later":[null]}""", "later[0]")]
    public async Task IsRefusedWithItsPath(string json, string path) =>
        Assert.Contains(
            $$$""""status":400,"errors":{"{{{path}}}":["The value is missing."]}}"""",
            (
                await new PostedParcelAnswers(
                    json,
                    new Routes(
                        new Post("/baskets")
                            .Taking(new JsonBody<Basket>())
                            .Responding(_ => "read", new Ok200())
                    )
                ).Answer("/baskets")
            ).Body
        );

    [Theory]
    [InlineData("""{}""")]
    [InlineData("""{"names":null,"tags":["Tea"],"later":["Tea"]}""")]
    [InlineData("""{"names":[],"goods":[{"parts":[]}],"labels":{},"rows":[[]]}""")]
    [InlineData("""{"notes":[null]}""")]
    [InlineData("""{"weights":[null,1]}""")]
    [InlineData("""{"hints":{"top":null}}""")]
    [InlineData("""{"own":[null]}""")]
    [InlineData("""{"groups":[[[[]]],[]]}""")]
    public async Task IsReadWhereItIsAllowed(string json) =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "\"read\""),
            await new PostedParcelAnswers(
                json,
                new Routes(
                    new Post("/baskets")
                        .Taking(new JsonBody<Basket>())
                        .Responding(_ => "read", new Ok200())
                )
            ).Answer("/baskets")
        );

    [Fact]
    public async Task IsRefusedInText() =>
        Assert.EndsWith(
            """"errors":{"names[0]":["The value is missing."]}}"""",
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new Post("/baskets")
                                .Taking(new JsonText<Basket>(new Base64Body()))
                                .Responding(_ => "read", new Ok200())
                        )
                    )
                ).Answer(
                    new HttpRequestMessage(HttpMethod.Post, "/baskets")
                    {
                        Content =
                            new StringContent(
                                new Base64Encoded("""{"names":[null]}""")
                                    .Str()
                            )
                    }
                )
            ).Body
        );

    [Fact]
    public async Task IsRefusedForFunction() =>
        Assert.EndsWith(
            """"errors":{"names[0]":["The value is missing."]}}"""",
            (
                await new PostedParcelAnswers(
                    """{"names":[null]}""",
                    new Routes(new Post("/baskets", (Basket _) => "read"))
                ).Answer("/baskets")
            ).Body
        );

    [Fact]
    public async Task IsRefusedInListThatIsTheBody() =>
        Assert.EndsWith(
            """"errors":{"[1]":["The value is missing."]}}"""",
            (
                await new PostedParcelAnswers(
                    """["Tea",null]""",
                    new Routes(
                        new Post("/names")
                            .Taking(new JsonBody<string[]>())
                            .Responding(_ => "read", new Ok200())
                    )
                ).Answer("/names")
            ).Body
        );

    [Theory]
    [InlineData("""{"names":[null]}""", HttpStatusCode.OK)]
    [InlineData("""{"counts":[null]}""", HttpStatusCode.BadRequest)]
    public async Task IsReadByAppWithUncheckedNulls(string json, HttpStatusCode expected) =>
        Assert.Equal(
            expected,
            (
                await new PostedParcelAnswers(
                    json,
                    new JsonRules(new UncheckedNulls()),
                    new Routes(
                        new Post("/baskets")
                            .Taking(new JsonBody<Basket>())
                            .Responding(_ => "read", new Ok200())
                    )
                ).Answer("/baskets")
            ).Status
        );
}
