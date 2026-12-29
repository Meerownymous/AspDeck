using AspDeck.Request;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace AspDeck.Tests.Request;

public sealed class SameOriginRuleTests
{
    [Theory]
    [InlineData("GET", true)]
    [InlineData("HEAD", true)]
    [InlineData("OPTIONS", true)]
    [InlineData("POST", false)]
    [InlineData("PUT", false)]
    [InlineData("PATCH", false)]
    [InlineData("DELETE", false)]
    public async Task RefusesChangesOfOtherWebsiteAlone(string method, bool allowed) =>
        Assert.Equal(
            allowed,
            await new SameOriginRule()
                .Allows(
                    new DefaultHttpContext
                    {
                        Request = { Method = method, Headers = { ["Sec-Fetch-Site"] = "cross-site" } }
                    }
                )
        );

    [Theory]
    [InlineData("same-origin", "https://other.example", true)]
    [InlineData("same-origin", "null", true)]
    [InlineData("none", "", true)]
    [InlineData("same-site", "https://shop.example", false)]
    [InlineData("cross-site", "", false)]
    [InlineData("same-origin, same-origin", "", false)]
    [InlineData("", "", true)]
    [InlineData("", "https://shop.example", true)]
    [InlineData("", "http://shop.example", true)]
    [InlineData("", "https://SHOP.example", true)]
    [InlineData("", "https://shop.example:8443", false)]
    [InlineData("", "https://api.shop.example", false)]
    [InlineData("", "https://shop.example.thief.example", false)]
    [InlineData("", "https://thief.example", false)]
    [InlineData("", "null", false)]
    public async Task TellsWhoSentPost(string sender, string origin, bool allowed) =>
        Assert.Equal(
            allowed,
            await new SameOriginRule()
                .Allows(
                    new DefaultHttpContext
                    {
                        Request =
                        {
                            Method = "POST",
                            Host = new HostString("shop.example"),
                            Headers = { ["Sec-Fetch-Site"] = sender, ["Origin"] = origin }
                        }
                    }
                )
        );

    [Theory]
    [InlineData("shop.example:443", "https://shop.example", true)]
    [InlineData("localhost:5001", "http://localhost:5001", true)]
    [InlineData("localhost:5001", "http://localhost:3000", false)]
    [InlineData("[::1]:5001", "http://[::1]:5001", true)]
    [InlineData("app-7.internal", "https://shop.example", false)]
    [InlineData("", "https://shop.example", false)]
    public async Task ComparesOriginWithHost(string host, string origin, bool allowed) =>
        Assert.Equal(
            allowed,
            await new SameOriginRule()
                .Allows(
                    new DefaultHttpContext
                    {
                        Request =
                        {
                            Method = "POST",
                            Host = new HostString(host),
                            Headers = { ["Origin"] = origin }
                        }
                    }
                )
        );
}
