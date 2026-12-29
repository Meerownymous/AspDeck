using System.Security.Cryptography;
using AspDeck.LoginKey;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.Repositories;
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
    public void ReadsTextWithFolderOfEarlierVersion()
    {
        const string SECRET =
            "CfDJ8PjZUmrIQO1MnWp4ZA-VtARp2939j6g78WoclsZalXBv0QlAGW9_TLrACug7kr_L0raBSladRjm4"
            + "WbiKe4rVXxsfumQHR4y2gIDHe48DZUiCkK1IcvTgz5N26bMLlTuj7Q";
        const string KEY = """
            <?xml version="1.0" encoding="utf-8"?>
            <key id="6a52d9f8-40c8-4ced-9d6a-78640f95b404" version="1">
              <creationDate>2026-12-29T15:50:15.874956Z</creationDate>
              <activationDate>2026-12-29T15:50:15.874956Z</activationDate>
              <expirationDate>2027-03-29T15:50:15.874956Z</expirationDate>
              <descriptor deserializerType="Microsoft.AspNetCore.DataProtection.AuthenticatedEncryption.ConfigurationModel.AuthenticatedEncryptorDescriptorDeserializer, Microsoft.AspNetCore.DataProtection, Version=10.0.0.0, Culture=neutral, PublicKeyToken=adb9793829ddae60">
                <descriptor>
                  <encryption algorithm="AES_256_CBC" />
                  <validation algorithm="HMACSHA256" />
                  <masterKey p4:requiresEncryption="true" xmlns:p4="http://schemas.asp.net/2015/03/dataProtection">
                    <!-- Warning: the key below is in an unencrypted form. -->
                    <value>J7eK8N4Ge+pKHtDpAhP+CGylt7XC7AVwOSZIV/smLwgN5RRS50MYIs/MKAxCQCNs/8k5z0hf+YQNT083gEzotA==</value>
                  </masterKey>
                </descriptor>
              </descriptor>
            </key>
            """;
        var folder = Directory.CreateTempSubdirectory();
        File.WriteAllText(
            Path.Combine(folder.FullName, "key-6a52d9f8-40c8-4ced-9d6a-78640f95b404.xml"),
            KEY
        );
        var text =
            new LoginDataProtectionProvider(new FolderLoginKeys(folder.FullName), "shop", NullLoggerFactory.Instance)
                .CreateProtector("cookie")
                .Unprotect(SECRET);
        folder.Delete(recursive: true);

        Assert.Equal("Green tea", text);
    }

    [Fact]
    public void ReadsTextOfAspNetRepository()
    {
        var folder = Directory.CreateTempSubdirectory();
        var secret =
            new LoginDataProtectionProvider(
                new FileSystemXmlRepository(folder, NullLoggerFactory.Instance),
                "shop",
                NullLoggerFactory.Instance
            ).CreateProtector("cookie")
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
        var keys = new RamXmlRepository();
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
    public void ReadsTextWithKeyThatCameLater()
    {
        var firstKeys = new RamXmlRepository();
        var secondKeys = new RamXmlRepository();
        var firstProtector =
            new LoginDataProtectionProvider(firstKeys, "shop", NullLoggerFactory.Instance)
                .CreateProtector("cookie");
        var secondProtector =
            new LoginDataProtectionProvider(secondKeys, "shop", NullLoggerFactory.Instance)
                .CreateProtector("cookie");
        var secret = firstProtector.Protect("Green tea");
        secondProtector.Protect("Black tea");
        foreach (var key in firstKeys.GetAllElements())
            secondKeys.StoreElement(key, "later");

        Assert.Equal(
            "Green tea",
            secondProtector.Unprotect(secret)
        );
    }
}
