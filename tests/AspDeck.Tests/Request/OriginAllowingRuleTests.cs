using AspDeck.Request;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace AspDeck.Tests.Request;

public sealed class OriginAllowingRuleTests
{
    [Theory]
    [InlineData("https://shop.example", false, true)]
    [InlineData("https://tea.example", false, true)]
    [InlineData("https://thief.example", false, false)]
    [InlineData("https://thief.example", true, true)]
    [InlineData("null", false, false)]
    [InlineData("", false, false)]
    public async Task AsksInnerRuleForOtherWebsites(string origin, bool innerAllows, bool allowed) =>
        Assert.Equal(
            allowed,
            await new OriginAllowingRule(
                new AsRequestRule(_ => innerAllows),
                "https://Shop.example/",
                "https://tea.example"
            ).Allows(
                new DefaultHttpContext { Request = { Method = "POST", Headers = { ["Origin"] = origin } } }
            )
        );

    [Fact]
    public async Task RefusesNameWithoutOrigin() => await
        Assert.ThrowsAsync<InvalidOperationException>(() =>
            new OriginAllowingRule(new SameOriginRule(), "shop.example")
                .Allows(new DefaultHttpContext())
        );
}
