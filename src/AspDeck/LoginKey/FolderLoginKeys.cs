using Microsoft.AspNetCore.DataProtection.Repositories;
using Microsoft.Extensions.Logging.Abstractions;

namespace AspDeck.LoginKey;

/// <summary>
/// Keys in the files of a folder, without encryption.
/// </summary>
// It makes the folder if it is missing, and throws at once if the path is empty.
public sealed class FolderLoginKeys(string path) : FileSystemXmlRepository(
    new DirectoryInfo(path),
    NullLoggerFactory.Instance
);
