using System.Security.Cryptography;
using AspDeck.Key;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AspDeck.Tests.Key;

public sealed class KeysDataProtectionProviderTests
{
    [Fact]
    public void ReadsTextOfProviderWithSameFolder()
    {
        var folder = Directory.CreateTempSubdirectory();
        var secret =
            new KeysDataProtectionProvider(new FolderKeys(folder.FullName), "shop", NullLoggerFactory.Instance)
                .CreateProtector("cookie")
                .Protect("Green tea");
        var text =
            new KeysDataProtectionProvider(new FolderKeys(folder.FullName), "shop", NullLoggerFactory.Instance)
                .CreateProtector("cookie")
                .Unprotect(secret);
        folder.Delete(recursive: true);

        Assert.Equal("Green tea", text);
    }

    [Fact]
    public void RefusesTextOfOtherApplicationName()
    {
        var keys = new RamKeys();
        var secret =
            new KeysDataProtectionProvider(keys, "shop", NullLoggerFactory.Instance)
                .CreateProtector("cookie")
                .Protect("Green tea");

        Assert.Throws<CryptographicException>(() =>
            new KeysDataProtectionProvider(keys, "office", NullLoggerFactory.Instance)
                .CreateProtector("cookie")
                .Unprotect(secret)
        );
    }

    [Fact]
    public async Task ReadsTextWithKeyThatCameLater()
    {
        var firstKeys = new RamKeys();
        var secondKeys = new RamKeys();
        var firstProtector =
            new KeysDataProtectionProvider(firstKeys, "shop", NullLoggerFactory.Instance)
                .CreateProtector("cookie");
        var secondProtector =
            new KeysDataProtectionProvider(secondKeys, "shop", NullLoggerFactory.Instance)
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
