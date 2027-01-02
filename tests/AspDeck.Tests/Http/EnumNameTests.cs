using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Host;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AspDeck.Tests.Http;

public sealed class EnumNameTests
{
    [Theory]
    [InlineData("one", """{"cup":"Orange"}""", """{"cup":"Orange"}""")]
    [InlineData("one", """{"cup":"oRANGE"}""", """{"cup":"Orange"}""")]
    [InlineData("one", """{"cup":" orange "}""", """{"cup":"Orange"}""")]
    [InlineData("one", """{"cup":"\u006frange"}""", """{"cup":"Orange"}""")]
    [InlineData("one", """{"cup":"sky-blue"}""", """{"cup":"sky-blue"}""")]
    [InlineData("one", """{"cup":"black, white"}""", """{"cup":"black, white"}""")]
    [InlineData("optional", """{"cup":"green"}""", """{"cup":"Green"}""")]
    [InlineData("optional", """{"cup":null}""", """{"cup":null}""")]
    [InlineData("several", """{"cup":["red","green"]}""", """{"cup":["Red","Green"]}""")]
    [InlineData("key", """{"orange":3}""", """{"Orange":3}""")]
    [InlineData("key", """{"sky-blue":3}""", """{"sky-blue":3}""")]
    [InlineData("flags", """{"cup":"read, write"}""", """{"cup":"ReadWrite"}""")]
    public async Task ReadsOneNameInJson(string kind, string json, string expected) =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, expected),
            await new HostAnswers(new TestedApp(new Routes(new ColorRoutes())))
                .Answer(
                    new HttpRequestMessage(HttpMethod.Post, $"/body/{kind}")
                    {
                        Content = new StringContent(json, new MediaTypeHeaderValue("application/json"))
                    }
                )
        );

    [Theory]
    [InlineData("one", """{"cup":"orange,yellow"}""", "cup")]
    [InlineData("one", """{"cup":"Green, sky-blue"}""", "cup")]
    [InlineData("one", """{"cup":"orange,orange"}""", "cup")]
    [InlineData("one", """{"cup":"orange,"}""", "cup")]
    [InlineData("one", """{"cup":"Blue"}""", "cup")]
    [InlineData("one", """{"cup":"1"}""", "cup")]
    [InlineData("one", """{"cup":1}""", "cup")]
    [InlineData("one", """{"cup":""}""", "cup")]
    [InlineData("optional", """{"cup":"orange,yellow"}""", "cup")]
    [InlineData("several", """{"cup":["red","orange,yellow"]}""", "cup[1]")]
    [InlineData("flags", """{"cup":"read,tea"}""", "cup")]
    public async Task RefusesOtherJsonAndNamesField(string kind, string json, string field)
    {
        var answer =
            await new HostAnswers(new TestedApp(new Routes(new ColorRoutes())))
                .Answer(
                    new HttpRequestMessage(HttpMethod.Post, $"/body/{kind}")
                    {
                        Content = new StringContent(json, new MediaTypeHeaderValue("application/json"))
                    }
                );

        Assert.Equal(
            (HttpStatusCode.BadRequest, true),
            (answer.Status, answer.Body.Contains($$"""{"{{field}}":["The value cannot be read."]}"""))
        );
    }

    [Theory]
    [InlineData("pink")]
    [InlineData("orange,yellow")]
    [InlineData("green,sky-blue")]
    [InlineData("1")]
    public async Task RefusesOtherKeyOfJson(string key) =>
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (
                await new HostAnswers(new TestedApp(new Routes(new ColorRoutes())))
                    .Answer(
                        new HttpRequestMessage(HttpMethod.Post, "/body/key")
                        {
                            Content =
                                new StringContent(
                                    $$"""{"{{key}}":3}""",
                                    new MediaTypeHeaderValue("application/json")
                                )
                        }
                    )
            ).Status
        );

    [Theory]
    [InlineData("ORANGE", HttpStatusCode.OK)]
    [InlineData("orange,yellow", HttpStatusCode.BadRequest)]
    [InlineData("1", HttpStatusCode.BadRequest)]
    public async Task ReadsOneNameInCamelCase(string color, HttpStatusCode expected) =>
        Assert.Equal(
            expected,
            (
                await new HostAnswers(
                    new PostApp(
                        (Dictionary<string, Color> colors) => colors,
                        new JsonRules(new CamelCaseEnums())
                    )
                ).Answer(
                    new HttpRequestMessage(HttpMethod.Post, "/drinks")
                    {
                        Content =
                            new StringContent(
                                $$"""{"cup":"{{color}}"}""",
                                new MediaTypeHeaderValue("application/json")
                            )
                    }
                )
            ).Status
        );

    [Theory]
    [InlineData("/path/Orange", "Orange")]
    [InlineData("/renamed/Orange", "Orange")]
    [InlineData("/query?color=Orange", "Orange")]
    [InlineData("/query?COLOR=Orange", "Orange")]
    [InlineData("/query?color=%20Orange%20", "Orange")]
    [InlineData("/optional?color=Orange", "Orange")]
    [InlineData("/optional", "")]
    [InlineData("/default", "Blue")]
    [InlineData("/several?color=Red&color=Orange", "Red+Orange")]
    [InlineData("/several", "")]
    [InlineData("/named?color=Orange", "Orange")]
    [InlineData("/record?color=Orange", "Orange")]
    [InlineData("/flags?access=Read,Write", "ReadWrite")]
    [InlineData("/flags?access=3", "ReadWrite")]
    [InlineData("/value?color=Orange", "\"Orange\"")]
    public async Task ReadsOneNameOutsideOfJson(string address, string expected) =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, expected),
            await new HostAnswers(new TestedApp(new Routes(new ColorRoutes())))
                .Answer(address)
        );

    [Theory]
    [InlineData("/path/Orange,Yellow")]
    [InlineData("/path/99")]
    [InlineData("/renamed/Orange,Yellow")]
    [InlineData("/query?color=Orange,Yellow")]
    [InlineData("/query?color=Orange&color=Yellow")]
    [InlineData("/query?color=Green,%20Blue")]
    [InlineData("/query?color=1")]
    [InlineData("/query?color=99")]
    [InlineData("/query?color=-1")]
    [InlineData("/optional?color=Orange,Yellow")]
    [InlineData("/default?color=Orange,Yellow")]
    [InlineData("/several?color=Red&color=Orange,Yellow")]
    [InlineData("/named?color=Orange,Yellow")]
    [InlineData("/record?color=Orange,Yellow")]
    [InlineData("/value?color=Orange,Yellow")]
    [InlineData("/value?color=1")]
    public async Task RefusesOtherTextAsUnknownName(string address)
    {
        var expected =
            await new HostAnswers(new TestedApp(new Routes(new ColorRoutes())))
                .Answer("/query?color=Pink");

        Assert.Equal(
            expected,
            await new HostAnswers(new TestedApp(new Routes(new ColorRoutes())))
                .Answer(address)
        );
    }

    [Theory]
    [InlineData("/header", "Orange", HttpStatusCode.OK)]
    [InlineData("/header", "Orange,Yellow", HttpStatusCode.BadRequest)]
    [InlineData("/header", "1", HttpStatusCode.BadRequest)]
    [InlineData("/headers", "Orange,Yellow", HttpStatusCode.OK)]
    [InlineData("/headers", "Orange,1", HttpStatusCode.BadRequest)]
    public async Task ReadsOneNameInHeader(string address, string color, HttpStatusCode expected) =>
        Assert.Equal(
            expected,
            (
                await new HostAnswers(new TestedApp(new Routes(new ColorRoutes())))
                    .Answer(new HttpRequestMessage(HttpMethod.Get, address) { Headers = { { "X-Color", color } } })
            ).Status
        );

    [Theory]
    [InlineData("Orange", HttpStatusCode.OK)]
    [InlineData("Orange,Yellow", HttpStatusCode.BadRequest)]
    [InlineData("1", HttpStatusCode.BadRequest)]
    public async Task ReadsOneNameInForm(string color, HttpStatusCode expected) =>
        Assert.Equal(
            expected,
            (
                await new HostAnswers(new TestedApp(new Routes(new ColorRoutes())))
                    .Answer(
                        new HttpRequestMessage(HttpMethod.Post, "/form")
                        {
                            Content = new FormUrlEncodedContent([new("color", color)])
                        }
                    )
            ).Status
        );

    [Fact]
    public async Task RefusesFormWithoutTokenAsUsual() =>
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (
                await new HostAnswers(
                    new TestedApp(
                        new AsIngredient(
                            app => app.Services.AddAntiforgery(),
                            Place.BeforeRoute,
                            app => app.UseAntiforgery()
                        ),
                        new Routes(new ColorRoutes())
                    )
                ).Answer(
                    new HttpRequestMessage(HttpMethod.Post, "/token")
                    {
                        Content = new FormUrlEncodedContent([new("color", "Orange")])
                    }
                )
            ).Status
        );

    [Fact]
    public async Task KeepsOtherValueWithNameOfEnumInBody() =>
        Assert.Equal(
            "Pink in Orange",
            (
                await new HostAnswers(new TestedApp(new Routes(new ColorRoutes())))
                    .Answer(
                        new HttpRequestMessage(HttpMethod.Put, "/repainted/Pink")
                        {
                            Content = JsonContent.Create("Orange")
                        }
                    )
            ).Body
        );

    [Theory]
    [InlineData("/query?color=Pink")]
    [InlineData("/query?color=Orange,Yellow")]
    public async Task ThrowsAtOtherTextIfAppWantsIt(string address) =>
        Assert.StartsWith(
            "Failed to bind parameter \"Color color\" from \"",
            (
                await new HostAnswers(
                    new TestedApp(
                        new AsIngredient(app =>
                            app.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true)
                        ),
                        new OnError(exception => Results.Text(exception.Message, statusCode: 500)),
                        new Routes(new ColorRoutes())
                    )
                ).Answer(address)
            ).Body
        );
}
