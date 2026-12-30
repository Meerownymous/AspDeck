using Microsoft.AspNetCore.DataProtection.Repositories;
using Microsoft.Extensions.Logging.Abstractions;

namespace AspDeck.LoginKey;

/// <summary>
/// Login keys in the files of a folder, without encryption.
/// </summary>
// It creates the folder if it is missing, and throws right away if the path is empty.
public sealed class FolderLoginKeys(string path) : FileSystemXmlRepository(
    new DirectoryInfo(path),
    NullLoggerFactory.Instance
);
