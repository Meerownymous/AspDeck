using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Microsoft.Extensions.Logging.Abstractions;

namespace AspDeck.LoginKey;

/// <summary>
/// Keys in the files of a folder, without encryption.
/// </summary>
// It makes the folder if it is missing.
public sealed class FolderLoginKeys(string path) : LoginKeysEnvelope(
    () =>
        Task.FromResult(
            Files(path)
                .GetAllElements()
                .Select(key => $"{key}")
                .ToArray()
        ),
    (name, key) =>
    {
        Files(path)
            .StoreElement(
                XElement.Parse(key),
                name
            );
        return Task.CompletedTask;
    }
)
{
    private static FileSystemXmlRepository Files(string path) =>
        new(new DirectoryInfo(path), NullLoggerFactory.Instance);
}
