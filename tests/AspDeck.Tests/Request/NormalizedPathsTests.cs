using AspDeck.Request;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace AspDeck.Tests.Request;

public sealed class NormalizedPathsTests
{
    [Theory]
    [InlineData("/assets", "/assets")]
    [InlineData("/assets/", "/assets")]
    [InlineData("/assets/icons", "/assets/icons")]
    [InlineData("/my files", "/my files")]
    [InlineData("/", "")]
    public void LeaveOutSlashAtEnd(string name, string path) =>
        Assert.Equal([new PathString(path)], new NormalizedPaths(name));

    [Theory]
    [InlineData("")]
    [InlineData("assets")]
    [InlineData("//assets")]
    [InlineData("/assets/*")]
    [InlineData("/assets/{file}")]
    [InlineData("/assets?page=1")]
    [InlineData("/my%20files")]
    [InlineData("\\assets")]
    [InlineData("https://shop.example/assets")]
    public void RefuseOtherNames(string name) =>
        Assert.StartsWith(
            $"\"{name}\" is no path.",
            Assert.Throws<InvalidOperationException>(() =>
                new NormalizedPaths("/tea", name)
                    .ToArray()
            ).Message
        );
}
