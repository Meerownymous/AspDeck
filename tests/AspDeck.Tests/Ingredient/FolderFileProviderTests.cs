using AspDeck.Ingredient;
using Microsoft.AspNetCore.Builder;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class FolderFileProviderTests
{
    [Fact]
    public void LooksForFolderAtFirstRead()
    {
        var builder = WebApplication.CreateBuilder();
        var files = new FolderFileProvider("none", builder.Environment, builder.Configuration);

        Assert.StartsWith(
            "The app has StaticFiles and no folder none in",
            Assert.Throws<InvalidOperationException>(() => files.GetFileInfo("tea.js")).Message
        );
    }
}
