using AspDeck.Request;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace AspDeck.Tests.Request;

public sealed class LoginlessRequestAllowingRuleTests
{
    [Theory]
    [InlineData("POST", "text/plain", "", "", true)]
    [InlineData("POST", "", "", "", true)]
    [InlineData("POST", "application/json", "", "Basic YWRhOnRlYQ==", true)]
    [InlineData("DELETE", "", "", "Basic YWRhOnRlYQ==", true)]
    [InlineData("POST", "", "", "Basic YWRhOnRlYQ==", false)]
    [InlineData("POST", "Text/Plain; charset=utf-8", "", "Basic YWRhOnRlYQ==", false)]
    [InlineData("POST", "multipart/form-data; boundary=tea", "", "Basic YWRhOnRlYQ==", false)]
    [InlineData("POST", "application/x-www-form-urlencoded", "", "Basic YWRhOnRlYQ==", false)]
    [InlineData("POST", "no media", "", "Basic YWRhOnRlYQ==", false)]
    [InlineData("POST", "text/plain", "login=ada", "", false)]
    [InlineData("POST", "application/json", "login=ada", "", false)]
    [InlineData("DELETE", "", "login=ada", "", false)]
    public async Task AllowsNamedWebsiteWithoutLoginOfBrowser(
        string method,
        string contentType,
        string cookie,
        string authorization,
        bool allowed
    )
    {
        var request = new DefaultHttpContext { Request = { Method = method } };
        request.Request.Headers.Origin = "https://shop.example";
        foreach (
            var (name, value) in
            new[] { ("Content-Type", contentType), ("Cookie", cookie), ("Authorization", authorization) }
                .Where(header => header.Item2.Length > 0)
        )
            request.Request.Headers[name] = value;

        Assert.Equal(
            allowed,
            await new LoginlessRequestAllowingRule(new SameOriginRule(), "https://shop.example")
                .Allows(request)
        );
    }

    [Theory]
    [InlineData("https://thief.example", false, false)]
    [InlineData("https://thief.example", true, true)]
    [InlineData("null", false, false)]
    public async Task AsksInnerRuleForOtherWebsites(string origin, bool innerAllows, bool allowed) =>
        Assert.Equal(
            allowed,
            await new LoginlessRequestAllowingRule(
                new AsRequestRule(_ => innerAllows),
                "https://shop.example"
            ).Allows(
                new DefaultHttpContext { Request = { Method = "POST", Headers = { ["Origin"] = origin } } }
            )
        );
}
