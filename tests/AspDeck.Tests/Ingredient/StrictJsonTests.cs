using System.Net;
using System.Net.Http.Headers;
using AspDeck.Tests.Host;
using AspDeck.Tests.Route;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class StrictJsonTests
{
    [Theory]
    [InlineData("""{"sugars":1,"size":"Small"}""")]
    [InlineData("""{"tea":null,"sugars":1,"size":"Small"}""")]
    [InlineData("""{"tea":"Green","size":"Small"}""")]
    [InlineData("""{"tea":"Green","sugars":null,"size":"Small"}""")]
    [InlineData("""{"tea":"Green","sugars":1}""")]
    [InlineData("""{"tea":"Green","sugars":1,"size":"Huge"}""")]
    [InlineData("""{"tea":"Green","sugars":1,"size":1}""")]
    [InlineData("""{"tea":"Green","sugars":1,"size":"1"}""")]
    public async Task RefusesUnnamed(string json)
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

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("""{"tea":"Green","sugars":1,"size":"Large"}""", "")]
    [InlineData("""{"tea":"Green","sugars":1,"size":"Large","note":null}""", "")]
    [InlineData("""{"tea":"Green","sugars":1,"size":"Large","note":"Hot"}""", "Hot")]
    public async Task ReadsWholeCup(string json, string note)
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
            $"Cup {{ Tea = Green, Sugars = 1, Size = Large, Note = {note} }}",
            await response.Content.ReadAsStringAsync()
        );
    }

    [Fact]
    public async Task ReadsStructWithIgnoredMember()
    {
        var url = new UnusedUrl()
            .Str();
        using var client = new HttpClient();
        using var app = new PostApp(url, (Tally tally) => $"{tally.Cups} cups");
        await app.StartAsync();
        using var response =
            await client.PostAsync(
                $"{url}/drinks",
                new StringContent("""{"cups":3}""", new MediaTypeHeaderValue("application/json"))
            );

        Assert.Equal("3 cups", await response.Content.ReadAsStringAsync());
    }
}
