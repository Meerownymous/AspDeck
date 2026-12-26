using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using AspDeck.Ingredient;
using AspDeck.Tests.Host;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class JsonTests
{
    [Fact]
    public async Task ReplacesStrictSettings()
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
                    options.Converters.Clear();
                })
            );
        await app.StartAsync();
        using var response =
            await client.PostAsync(
                $"{url}/cups",
                new StringContent("""{"tea":null,"size":1}""", new MediaTypeHeaderValue("application/json"))
            );

        Assert.Equal(
            "Cup { Tea = , Sugars = 0, Size = Large, Note =  }",
            await response.Content.ReadAsStringAsync()
        );
    }

    [Fact]
    public async Task KeepsStrictSettingsItLeavesAlone()
    {
        var url = new UnusedUrl()
            .Str();
        using var client = new HttpClient();
        using var app =
            new TeaApp(
                url,
                new Json(options => options.PropertyNamingPolicy = JsonNamingPolicy.KebabCaseUpper)
            );
        await app.StartAsync();
        using var response =
            await client.PostAsync(
                $"{url}/cups",
                new StringContent("""{"TEA":"Green","SIZE":"Small"}""", new MediaTypeHeaderValue("application/json"))
            );

        Assert.Contains("\"SUGARS\":", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task RefusesSecondBeforeStart()
    {
        using var app =
            new TeaApp(
                new UnusedUrl()
                    .Str(),
                new Json(_ => { }),
                new Json(_ => { })
            );

        Assert.Contains(
            "Json, Json",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task PrefersConverterOfApp()
    {
        var url = new UnusedUrl()
            .Str();
        using var client = new HttpClient();
        using var app =
            new TeaApp(
                url,
                new Json(options =>
                    options.Converters.Add(
                        new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseUpper, allowIntegerValues: false)
                    )
                )
            );
        await app.StartAsync();
        using var response =
            await client.PostAsync(
                $"{url}/cups",
                new StringContent("""{"tea":"Green","sugars":1,"size":"EXTRA_LARGE"}""", new MediaTypeHeaderValue("application/json"))
            );

        Assert.EndsWith(
            """
            Size = ExtraLarge, Note =  }
            """,
            await response.Content.ReadAsStringAsync()
        );
    }
}
