using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using AspDeck.Ingredient;
using AspDeck.Tests.Host;
using AspDeck.Tests.Route;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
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
        var url = new UnusedUrl()
            .Str();
        using var client = new HttpClient();
        using var app = new TeaApp(environment, url);
        await app.StartAsync();
        using var response =
            await client.PostAsync(
                $"{url}/cups",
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
        var url = new UnusedUrl()
            .Str();
        using var client = new HttpClient();
        using var app = new TeaApp(url);
        await app.StartAsync();
        using var response =
            await client.PostAsync(
                $"{url}{path}",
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
        var url = new UnusedUrl()
            .Str();
        using var client = new HttpClient();
        using var app = new TeaApp(url);
        await app.StartAsync();
        using var response =
            await client.PostAsync(
                $"{url}/cups",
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
        var url = new UnusedUrl()
            .Str();
        using var client = new HttpClient();
        using var app = new TeaApp(url);
        await app.StartAsync();
        using var response =
            await client.PostAsync(
                $"{url}/trays",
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
        var url = new UnusedUrl()
            .Str();
        using var client = new HttpClient();
        using var app =
            new TeaApp(
                url,
                new AsIngredient(
                    Place.BeforeRoute,
                    app => app.Use((HttpContext context, RequestDelegate _) =>
                        Results.Text("No tea today.", statusCode: 400)
                            .ExecuteAsync(context)
                    )
                )
            );
        await app.StartAsync();
        using var response =
            await client.PostAsync(
                $"{url}/cups",
                new StringContent("{}", new MediaTypeHeaderValue("application/json"))
            );

        Assert.Equal("No tea today.", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task NamesOnlyWhatSettingsRefuse()
    {
        var url = new UnusedUrl()
            .Str();
        using var client = new HttpClient();
        using var app =
            new TeaApp(
                url,
                new Json(options =>
                {
                    options.RespectNullableAnnotations = false;
                    options.RespectRequiredConstructorParameters = false;
                })
            );
        await app.StartAsync();
        using var response =
            await client.PostAsync(
                $"{url}/cups",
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
        var url = new UnusedUrl()
            .Str();
        using var client = new HttpClient();
        using var app =
            new PostApp(url, (Price price) => $"{price}");
        await app.StartAsync();
        using var response =
            await client.PostAsync(
                $"{url}/drinks",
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
        var url = new UnusedUrl()
            .Str();
        using var client = new HttpClient();
        using var app =
            new PostApp(url, (Price?[] prices) => prices.Length);
        await app.StartAsync();
        using var response =
            await client.PostAsync(
                $"{url}/drinks",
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
        var url = new UnusedUrl()
            .Str();
        using var client = new HttpClient();
        using var app =
            new PostApp(url, (Drink drink) => drink.Name);
        await app.StartAsync();
        using var response =
            await client.PostAsync(
                $"{url}/drinks",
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
        var url = new UnusedUrl()
            .Str();
        using var client = new HttpClient();
        using var app =
            new PostApp(url, (FreeNote note) => note.Author);
        await app.StartAsync();
        using var response =
            await client.PostAsync(
                $"{url}/drinks",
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
        var url = new UnusedUrl()
            .Str();
        using var client = new HttpClient();
        using var app =
            new TeaApp(url);
        await app.StartAsync();
        using var response =
            await client.PostAsync(
                $"{url}/cups",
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
        var url = new UnusedUrl()
            .Str();
        using var client = new HttpClient();
        using var app =
            new TeaApp(url, new Json(options => options.Converters.Insert(0, new FailingSizeConverter())));
        await app.StartAsync();
        using var response =
            await client.PostAsync(
                $"{url}/cups",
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
        var url = new UnusedUrl()
            .Str();
        using var client = new HttpClient();
        using var app =
            new TeaApp(url, new Json(options => options.TypeInfoResolver = JsonTypeInfoResolver.Combine(CupContext.Default)));
        await app.StartAsync();
        using var response =
            await client.PostAsync(
                $"{url}/cups",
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
        var url = new UnusedUrl()
            .Str();
        using var client = new HttpClient();
        using var app =
            new TeaApp(
                url,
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
        using var response =
            await client.PostAsync(
                $"{url}/cups",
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
