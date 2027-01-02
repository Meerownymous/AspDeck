using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.FileProviders;

namespace AspDeck.Ingredient;

/// <summary>
/// Folder whose files an app serves below a path.
/// </summary>
public sealed record ServedFolder(PathString Path, string Name, IFileProvider Files);
