using System.Security.Cryptography;
using AspDeck.LoginKey;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AspDeck.Tests.LoginKey;

public sealed class LoginDataProtectionProviderTests
{
    [Fact]
    public void ReadsTextOfProviderWithSameFolder()
    {
        var folder = Directory.CreateTempSubdirectory();
        var secret =
            new LoginDataProtectionProvider(new FolderLoginKeys(folder.FullName), "shop", NullLoggerFactory.Instance)
                .CreateProtector("cookie")
                .Protect("Green tea");
        var text =
            new LoginDataProtectionProvider(new FolderLoginKeys(folder.FullName), "shop", NullLoggerFactory.Instance)
                .CreateProtector("cookie")
                .Unprotect(secret);
        folder.Delete(recursive: true);

        Assert.Equal("Green tea", text);
    }

    [Fact]
    public void RefusesTextOfOtherApplicationName()
    {
        var keys = new RamLoginKeys();
        var secret =
            new LoginDataProtectionProvider(keys, "shop", NullLoggerFactory.Instance)
                .CreateProtector("cookie")
                .Protect("Green tea");

        Assert.Throws<CryptographicException>(() =>
            new LoginDataProtectionProvider(keys, "office", NullLoggerFactory.Instance)
                .CreateProtector("cookie")
                .Unprotect(secret)
        );
    }

    [Fact]
    public async Task ReadsTextWithKeyThatCameLater()
    {
        var firstKeys = new RamLoginKeys();
        var secondKeys = new RamLoginKeys();
        var firstProtector =
            new LoginDataProtectionProvider(firstKeys, "shop", NullLoggerFactory.Instance)
                .CreateProtector("cookie");
        var secondProtector =
            new LoginDataProtectionProvider(secondKeys, "shop", NullLoggerFactory.Instance)
                .CreateProtector("cookie");
        var secret = firstProtector.Protect("Green tea");
        secondProtector.Protect("Black tea");
        foreach (var key in await firstKeys.All())
            await secondKeys.Add("later", key);

        Assert.Equal(
            "Green tea",
            secondProtector.Unprotect(secret)
        );
    }
}
