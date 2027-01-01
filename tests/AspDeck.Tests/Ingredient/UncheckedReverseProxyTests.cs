using AspDeck.Ingredient;
using AspDeck.Testing;
using AspDeck.Tests.Host;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class UncheckedReverseProxyTests
{
    [Theory]
    [InlineData("10.0.0.4")]
    [InlineData("203.0.113.99")]
    [InlineData("::1")]
    [InlineData("")]
    public async Task TakesAddressFromEverySender(string sender)
    {
        Assert.Equal(
            "https://127.0.0.1:5001 203.0.113.7",
            (
                await new HostAnswers(new AddressTellingApp(sender, new UncheckedReverseProxy()))
                    .Answer(
                        new HttpRequestMessage(HttpMethod.Get, "http://127.0.0.1:5001/")
                        {
                            Headers =
                            {
                                { "X-Forwarded-Proto", "https" },
                                { "X-Forwarded-Host", "thief.example" },
                                { "X-Forwarded-For", "203.0.113.7" }
                            }
                        }
                    )
            ).Body
        );
    }

    [Fact]
    public async Task TakesLastEntryOfEachHeader()
    {
        Assert.Equal(
            "https://127.0.0.1:5001 203.0.113.7",
            (
                await new HostAnswers(new AddressTellingApp("10.0.0.4", new UncheckedReverseProxy()))
                    .Answer(
                        new HttpRequestMessage(HttpMethod.Get, "http://127.0.0.1:5001/")
                        {
                            Headers =
                            {
                                { "X-Forwarded-Proto", "http, https" },
                                { "X-Forwarded-For", "198.51.100.1, 203.0.113.7" }
                            }
                        }
                    )
            ).Body
        );
    }
}
