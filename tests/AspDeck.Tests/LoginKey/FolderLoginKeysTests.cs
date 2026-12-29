using System.Xml.Linq;
using AspDeck.LoginKey;
using Xunit;

namespace AspDeck.Tests.LoginKey;

public sealed class FolderLoginKeysTests
{
    [Fact]
    public void KeepsKeysForNextObject()
    {
        var folder = Directory.CreateTempSubdirectory();
        new FolderLoginKeys(folder.FullName)
            .StoreElement(
                XElement.Parse("<key id=\"1\" />"),
                "first"
            );
        new FolderLoginKeys(folder.FullName)
            .StoreElement(
                XElement.Parse("<key id=\"2\" />"),
                "second"
            );
        var keys =
            new FolderLoginKeys(folder.FullName)
                .GetAllElements();
        folder.Delete(recursive: true);

        Assert.Equal(
            ["<key id=\"1\" />", "<key id=\"2\" />"],
            keys
                .Select(key => $"{key}")
                .Order()
        );
    }

    [Fact]
    public void MakesMissingFolder()
    {
        var folder = Directory.CreateTempSubdirectory();
        var path = Path.Combine(folder.FullName, "login", "keys");
        new FolderLoginKeys(path)
            .StoreElement(
                XElement.Parse("<key id=\"1\" />"),
                "first"
            );
        var files = Directory.GetFiles(path);
        folder.Delete(recursive: true);

        Assert.Single(files);
    }

    [Fact]
    public void HasNoKeysInNewFolder()
    {
        var folder = Directory.CreateTempSubdirectory();
        var keys =
            new FolderLoginKeys(folder.FullName)
                .GetAllElements();
        folder.Delete(recursive: true);

        Assert.Empty(keys);
    }

    [Fact]
    public void ShowsKeysToOwnAccountAlone()
    {
        const UnixFileMode OWNER_ALONE = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        var folder = Directory.CreateTempSubdirectory();
        new FolderLoginKeys(folder.FullName)
            .StoreElement(
                XElement.Parse("<key id=\"1\" />"),
                "first"
            );
        var file =
            folder
                .GetFiles()
                .Single();
        var mode = OperatingSystem.IsWindows() ? OWNER_ALONE : file.UnixFileMode;
        folder.Delete(recursive: true);

        Assert.Equal(OWNER_ALONE, mode);
    }
}
