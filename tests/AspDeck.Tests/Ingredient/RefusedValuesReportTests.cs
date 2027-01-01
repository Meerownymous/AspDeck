using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using AspDeck.Ingredient;
using AspDeck.Tests.Feature;
using AspDeck.Tests.Host;
using AspDeck.Tests.Route;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Tonga.Text;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class RefusedValuesReportTests
{
    [Theory]
    [InlineData("Production")]
    [InlineData("Development")]
    public async Task NamesEachMissingValue(string environment)
    {
        using var app = new TeaApp(environment);
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response =
            await client.PostAsync(
                "/cups",
                new StringContent("""{"tea":null}""", new MediaTypeHeaderValue("application/json"))
            );

        Assert.Equal(
            """
            400 application/problem+json {"type":"https://tools.ietf.org/html/rfc9110#section-15.5.1","title":"One or more validation errors occurred.","status":400,"errors":{"tea":["The value is missing."],"sugars":["The value is missing."],"size":["The value is missing."]}}
            """,
            $"{(int)response.StatusCode} {response.Content.Headers.ContentType} {await response.Content.ReadAsStringAsync()}"
        );
    }

    [Theory]
    [InlineData(
        "/cups",
        """{"tea":"Green","sugars":"many","size":"Huge"}""",
        """{"sugars":["The value cannot be read."],"size":["The value cannot be read."]}"""
    )]
    [InlineData(
        "/cups",
        """{"TEA":"Green","tea":null,"Sugars":1}""",
        """{"tea":["The value is missing."],"size":["The value is missing."]}"""
    )]
    [InlineData(
        "/refills",
        """{"size":1}""",
        """{"tea":["The value is missing."]}"""
    )]
    [InlineData(
        "/trays",
        """{"table":"4","cups":[{"tea":"Green","sugars":1,"size":"Small"},{"sugars":1,"size":"Small"}],"spares":{"shelf":"Huge"}}""",
        """{"cups[1].tea":["The value is missing."],"spares.shelf":["The value cannot be read."]}"""
    )]
    public async Task NamesPathAndReason(string path, string json, string errors)
    {
        using var app = new TeaApp();
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response =
            await client.PostAsync(
                path,
                new StringContent(json, new MediaTypeHeaderValue("application/json"))
            );

        Assert.EndsWith(
            $"\"errors\":{errors}}}",
            await response.Content.ReadAsStringAsync()
        );
    }

    [Theory]
    [InlineData("""{"tea":""")]
    [InlineData("null")]
    [InlineData("")]
    public async Task StaysEmptyWithoutValues(string json)
    {
        using var app = new TeaApp();
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response =
            await client.PostAsync(
                "/cups",
                new StringContent(json, new MediaTypeHeaderValue("application/json"))
            );

        Assert.Equal(
            "400 ",
            $"{(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}"
        );
    }

    [Fact]
    public async Task NamesHundredValuesAtMost()
    {
        using var app = new TeaApp();
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response =
            await client.PostAsync(
                "/trays",
                new StringContent(
                    $$$"""{"table":"4","cups":[{{{new Joined(",", Enumerable.Repeat("{}", 500)).Str()}}}],"spares":{}}""",
                    new MediaTypeHeaderValue("application/json")
                )
            );
        using var answer =
            JsonDocument.Parse(
                await response.Content.ReadAsStringAsync()
            );

        Assert.Equal(
            100,
            answer.RootElement
                .GetProperty("errors")
                .EnumerateObject()
                .Count()
        );
    }

    [Fact]
    public async Task LeavesOwn400()
    {
        using var app =
            new TeaApp(
                new AsIngredient(
                    Place.BeforeRoute,
                    app => app.Use((HttpContext context, RequestDelegate _) =>
                        Results.Text("No tea today.", statusCode: 400)
                            .ExecuteAsync(context)
                    )
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response =
            await client.PostAsync(
                "/cups",
                new StringContent("{}", new MediaTypeHeaderValue("application/json"))
            );

        Assert.Equal("No tea today.", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task NamesOnlyWhatRulesRefuse()
    {
        using var app =
            new TeaApp(
                new Json(
                    new GivenJsonRules(options =>
                    {
                        options.RespectNullableAnnotations = false;
                        options.RespectRequiredConstructorParameters = false;
                    })
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response =
            await client.PostAsync(
                "/cups",
                new StringContent("""{"tea":null,"size":"Huge"}""", new MediaTypeHeaderValue("application/json"))
            );

        Assert.EndsWith(
            """
            "errors":{"size":["The value cannot be read."]}}
            """,
            await response.Content.ReadAsStringAsync()
        );
    }

    [Fact]
    public async Task NamesMissingValuesOfStruct()
    {
        using var app =
            new PostApp((Price price) => $"{price}");
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response =
            await client.PostAsync(
                "/drinks",
                new StringContent("""{}""", new MediaTypeHeaderValue("application/json"))
            );

        Assert.EndsWith(
            """
            "errors":{"currency":["The value is missing."],"amount":["The value is missing."]}}
            """,
            await response.Content.ReadAsStringAsync()
        );
    }

    [Fact]
    public async Task NamesMissingValueInNullableStruct()
    {
        using var app =
            new PostApp((Price?[] prices) => prices.Length);
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response =
            await client.PostAsync(
                "/drinks",
                new StringContent("""[null,{"currency":"EUR"}]""", new MediaTypeHeaderValue("application/json"))
            );

        Assert.EndsWith(
            """
            "errors":{"[1].amount":["The value is missing."]}}
            """,
            await response.Content.ReadAsStringAsync()
        );
    }

    [Fact]
    public async Task NamesMissingValueOfDerived()
    {
        using var app =
            new PostApp((Drink drink) => drink.Name);
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response =
            await client.PostAsync(
                "/drinks",
                new StringContent("""{"$type":"coffee","name":"Mocha"}""", new MediaTypeHeaderValue("application/json"))
            );

        Assert.EndsWith(
            """
            "errors":{"shots":["The value is missing."]}}
            """,
            await response.Content.ReadAsStringAsync()
        );
    }

    [Fact]
    public async Task LeavesNullThatJsonElementReads()
    {
        using var app =
            new PostApp((FreeNote note) => note.Author);
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response =
            await client.PostAsync(
                "/drinks",
                new StringContent("""{"content":null}""", new MediaTypeHeaderValue("application/json"))
            );

        Assert.EndsWith(
            """
            "errors":{"author":["The value is missing."]}}
            """,
            await response.Content.ReadAsStringAsync()
        );
    }

    [Fact]
    public async Task NamesValueAheadOfItsDouble()
    {
        using var app =
            new TeaApp();
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response =
            await client.PostAsync(
                "/cups",
                new StringContent("""{"tea":null,"tea":"Green","sugars":1,"size":"Small"}""", new MediaTypeHeaderValue("application/json"))
            );

        Assert.EndsWith(
            """
            "errors":{"tea":["The value is missing."]}}
            """,
            await response.Content.ReadAsStringAsync()
        );
    }

    [Fact]
    public async Task NamesValueItsConverterFailsAt()
    {
        using var app =
            new TeaApp(
                new Json(
                    new GivenJsonRules(options => options.Converters.Insert(0, new FailingSizeConverter()))
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response =
            await client.PostAsync(
                "/cups",
                new StringContent("""{"tea":null,"size":"Small"}""", new MediaTypeHeaderValue("application/json"))
            );

        Assert.EndsWith(
            """
            "errors":{"tea":["The value is missing."],"sugars":["The value is missing."],"size":["The value cannot be read."]}}
            """,
            await response.Content.ReadAsStringAsync()
        );
    }

    [Fact]
    public async Task AnswersWithSourceGeneratedJson()
    {
        using var app =
            new TeaApp(
                new Json(
                    new GivenJsonRules(options =>
                        options.TypeInfoResolver = JsonTypeInfoResolver.Combine(CupContext.Default)
                    )
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response =
            await client.PostAsync(
                "/cups",
                new StringContent("""{"tea":"Green","size":"Small"}""", new MediaTypeHeaderValue("application/json"))
            );

        Assert.EndsWith(
            """
            "errors":{"sugars":["The value is missing."]}}
            """,
            await response.Content.ReadAsStringAsync()
        );
    }

    [Fact]
    public async Task ReadsBodyMiddlewarePutInPlace()
    {
        using var app =
            new TeaApp(
                new AsIngredient(
                    Place.BeforeRoute,
                    app =>
                        app.Use(async (context, next) =>
                        {
                            using var reader = new StreamReader(context.Request.Body);
                            context.Request.Body =
                                new MemoryStream(
                                    Encoding.UTF8.GetBytes(
                                        (await reader.ReadToEndAsync())
                                            .Replace("drink", "tea")
                                    )
                                );
                            await next(context);
                        })
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response =
            await client.PostAsync(
                "/cups",
                new StringContent("""{"drink":"Green","size":"Small"}""", new MediaTypeHeaderValue("application/json"))
            );

        Assert.EndsWith(
            """
            "errors":{"sugars":["The value is missing."]}}
            """,
            await response.Content.ReadAsStringAsync()
        );
    }
}
