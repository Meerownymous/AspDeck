using AspDeck.Request;
using Xunit;

namespace AspDeck.Tests.Request;

public sealed class NormalizedOriginsTests
{
    [Theory]
    [InlineData("https://shop.example", "https://shop.example")]
    [InlineData("https://shop.example/", "https://shop.example")]
    [InlineData("https://Shop.Example:443", "https://shop.example")]
    [InlineData("http://localhost:3000", "http://localhost:3000")]
    [InlineData("http://127.0.0.1:80", "http://127.0.0.1")]
    [InlineData("http://[::1]:3000", "http://[::1]:3000")]
    [InlineData("https://grüntee.example", "https://xn--grntee-4ya.example")]
    [InlineData("https://grüntee.example:8443", "https://xn--grntee-4ya.example:8443")]
    public void AreSpelledAsInBrowser(string name, string origin) =>
        Assert.Equal([origin], new NormalizedOrigins(name));

    [Theory]
    [InlineData("")]
    [InlineData("*")]
    [InlineData("null")]
    [InlineData("shop.example")]
    [InlineData("localhost:3000")]
    [InlineData("//shop.example")]
    [InlineData("/orders")]
    [InlineData("https://")]
    [InlineData("https://*")]
    [InlineData("https://*.shop.example")]
    [InlineData("https://shop.example/orders")]
    [InlineData("https://shop.example?page=1")]
    [InlineData("https://shop.example#orders")]
    [InlineData("https://ada@shop.example")]
    [InlineData("https://shop.example, https://tea.example")]
    [InlineData("ftp://shop.example")]
    [InlineData("file:///shop")]
    public void RefuseOtherNames(string name) =>
        Assert.StartsWith(
            $"\"{name}\" is no origin of a website.",
            Assert.Throws<InvalidOperationException>(() =>
                new NormalizedOrigins("https://tea.example", name)
                    .ToArray()
            ).Message
        );
}
