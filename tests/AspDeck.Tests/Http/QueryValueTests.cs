using System.Net;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.OpenApi;
using Xunit;

namespace AspDeck.Tests.Http;

public sealed class QueryValueTests
{
    [Theory]
    [InlineData("count?count=3")]
    [InlineData("count?COUNT=3")]
    [InlineData("count?count=3&page=4")]
    [InlineData("count?count=3&count=4")]
    [InlineData("count?count=tea")]
    [InlineData("count?count=")]
    [InlineData("count")]
    [InlineData("page?page=3")]
    [InlineData("page?page=tea")]
    [InlineData("page?page=")]
    [InlineData("page?value=3")]
    [InlineData("page")]
    [InlineData("name?name=Red%20Rose")]
    [InlineData("name?name=")]
    [InlineData("name")]
    public async Task AnswersAsFunctionWithParameter(string path)
    {
        var expected =
            await new HostAnswers(new TestedApp(new Routes(new QueryEchoRoutes())))
                .Answer($"/function/{path}");

        Assert.Equal(
            expected,
            await new HostAnswers(new TestedApp(new Routes(new QueryEchoRoutes())))
                .Answer($"/method/{path}")
        );
    }

    [Theory]
    [InlineData("", HttpStatusCode.OK)]
    [InlineData("?page=3", HttpStatusCode.OK)]
    [InlineData("?page=tea", HttpStatusCode.BadRequest)]
    public async Task ReadsNumberOrFallback(string query, HttpStatusCode expected) =>
        Assert.Equal(
            expected,
            (
                await new HostAnswers(new TestedApp(new Routes(new QueryEchoRoutes())))
                    .Answer($"/method/page{query}")
            ).Status
        );

    [Theory]
    [InlineData("count")]
    [InlineData("page")]
    [InlineData("name")]
    public async Task IsDescribedAsParameterOfFunction(string name)
    {
        var expected =
            await new DescriptionAnswers(
                new QueryEchoRoutes(),
                "paths",
                $"/function/{name}",
                "get",
                "parameters"
            ).Answer("/openapi.json");

        Assert.Equal(
            expected,
            await new DescriptionAnswers(
                new QueryEchoRoutes(),
                "paths",
                $"/method/{name}",
                "get",
                "parameters"
            ).Answer("/openapi.json")
        );
    }
}
