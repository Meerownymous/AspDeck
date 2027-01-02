using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Feature;
using AspDeck.Tests.Host;
using AspDeck.Tests.Route;
using Microsoft.AspNetCore.TestHost;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class JsonRulesTests
{
    [Fact]
    public async Task ReplacesStrictRules()
    {
        using var app =
            new TeaApp(
                new JsonRules(
                    new GivenJsonRules(options =>
                    {
                        options.RespectNullableAnnotations = false;
                        options.RespectRequiredConstructorParameters = false;
                        options.Converters.Clear();
                    })
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response =
            await client.PostAsync(
                "/cups",
                new StringContent("""{"tea":null,"size":1}""", new MediaTypeHeaderValue("application/json"))
            );

        Assert.Equal(
            "Cup { Tea = , Sugars = 0, Size = Large, Note =  }",
            await response.Content.ReadAsStringAsync()
        );
    }

    [Fact]
    public async Task KeepsStrictRulesItLeavesAlone()
    {
        using var app =
            new TeaApp(
                new JsonRules(new GivenJsonRules(options => options.PropertyNamingPolicy = JsonNamingPolicy.KebabCaseUpper))
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response =
            await client.PostAsync(
                "/cups",
                new StringContent("""{"TEA":"Green","SIZE":"Small"}""", new MediaTypeHeaderValue("application/json"))
            );

        Assert.Contains("\"SUGARS\":", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task RefusesSecondBeforeStart()
    {
        using var app =
            new TeaApp(
                new JsonRules(),
                new JsonRules()
            );

        Assert.Contains(
            "JsonRules, JsonRules",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task PrefersConverterOfApp()
    {
        using var app =
            new TeaApp(
                new JsonRules(
                    new GivenJsonRules(options =>
                        options.Converters.Add(
                            new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseUpper, allowIntegerValues: false)
                        )
                    )
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response =
            await client.PostAsync(
                "/cups",
                new StringContent("""{"tea":"Green","sugars":1,"size":"EXTRA_LARGE"}""", new MediaTypeHeaderValue("application/json"))
            );

        Assert.EndsWith(
            """
            Size = ExtraLarge, Note =  }
            """,
            await response.Content.ReadAsStringAsync()
        );
    }

    [Fact]
    public async Task PrefersConverterOfLastFeature() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "\"EXTRA_LARGE\""),
            await new HostAnswers(
                new TestedApp(
                    new JsonRules(
                        new CamelCaseEnums(),
                        new GivenJsonRules(options =>
                            options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseUpper))
                        )
                    ),
                    new Routes(new Get("/size", () => CupSize.ExtraLarge))
                )
            ).Answer("/size")
        );

    [Fact]
    public async Task KeepsFeatureOutOfOtherEnvironment() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "\"ExtraLarge\""),
            await new HostAnswers(
                new TestedApp(
                    new JsonRules(
                        new CamelCaseEnums()
                            .In("Staging")
                    ),
                    new Routes(new Get("/size", () => CupSize.ExtraLarge))
                )
            ).Answer("/size")
        );
}
