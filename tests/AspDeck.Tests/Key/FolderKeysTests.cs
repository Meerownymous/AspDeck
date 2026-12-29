using AspDeck.Key;
using Xunit;

namespace AspDeck.Tests.Key;

public sealed class FolderKeysTests
{
    [Fact]
    public async Task KeepsKeysForNextObject()
    {
        var folder = Directory.CreateTempSubdirectory();
        await new FolderKeys(folder.FullName)
            .Add("first", "<key id=\"1\" />");
        await new FolderKeys(folder.FullName)
            .Add("second", "<key id=\"2\" />");
        var keys =
            await new FolderKeys(folder.FullName)
                .All();
        folder.Delete(recursive: true);

        Assert.Equal(
            ["<key id=\"1\" />", "<key id=\"2\" />"],
            keys.Order()
        );
    }

    [Fact]
    public async Task MakesMissingFolder()
    {
        var folder = Directory.CreateTempSubdirectory();
        var path = Path.Combine(folder.FullName, "login", "keys");
        await new FolderKeys(path)
            .Add("first", "<key id=\"1\" />");
        var files = Directory.GetFiles(path);
        folder.Delete(recursive: true);

        Assert.Single(files);
    }

    [Fact]
    public async Task HasNoKeysInNewFolder()
    {
        var folder = Directory.CreateTempSubdirectory();
        var keys =
            await new FolderKeys(folder.FullName)
                .All();
        folder.Delete(recursive: true);

        Assert.Empty(keys);
    }

    [Fact]
    public async Task ShowsKeysToOwnAccountAlone()
    {
        const UnixFileMode OWNER_ALONE = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        var folder = Directory.CreateTempSubdirectory();
        await new FolderKeys(folder.FullName)
            .Add("first", "<key id=\"1\" />");
        var file =
            folder
                .GetFiles()
                .Single();
        var mode = OperatingSystem.IsWindows() ? OWNER_ALONE : file.UnixFileMode;
        folder.Delete(recursive: true);

        Assert.Equal(OWNER_ALONE, mode);
    }
}
