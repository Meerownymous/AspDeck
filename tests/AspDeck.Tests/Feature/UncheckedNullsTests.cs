using System.Net;
using System.Net.Http.Headers;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Testing;
using AspDeck.Tests.Host;
using Xunit;

namespace AspDeck.Tests.Feature;

public sealed class UncheckedNullsTests
{
    [Theory]
    [InlineData("""{"tea":null,"sugars":1,"size":"Small"}""", HttpStatusCode.OK)]
    [InlineData("""{"sugars":1,"size":"Small"}""", HttpStatusCode.BadRequest)]
    [InlineData("""{"tea":"Green","sugars":null,"size":"Small"}""", HttpStatusCode.BadRequest)]
    public async Task OnlyLetNullOfReferencePass(string cup, HttpStatusCode expected) =>
        Assert.Equal(
            expected,
            (
                await new HostAnswers(
                    new TeaApp(
                        new Json(new UncheckedNulls())
                    )
                ).Answer(
                    new HttpRequestMessage(HttpMethod.Post, "/cups")
                    {
                        Content = new StringContent(cup, new MediaTypeHeaderValue("application/json"))
                    }
                )
            ).Status
        );
}
