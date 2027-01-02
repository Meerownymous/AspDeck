using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.StaticWebAssets;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Primitives;

namespace AspDeck.Ingredient;

/// <summary>
/// Files in a folder of an app.
/// </summary>
// It looks for the folder where the app runs and next to its program. It also finds the web root of ASP.NET, usually
// wwwroot, in the project the app was built from. The first read throws if there is no such folder, or if the app itself
// is in it.
public sealed class FolderFileProvider(
    string folder, IWebHostEnvironment environment, IConfiguration configuration
) : IFileProvider
{
    private readonly Lazy<IFileProvider> inner = new(() => FolderOrThrow(folder, environment, configuration));

    public IFileInfo GetFileInfo(string subpath) => inner.Value.GetFileInfo(subpath);

    public IDirectoryContents GetDirectoryContents(string subpath) => inner.Value.GetDirectoryContents(subpath);

    public IChangeToken Watch(string filter) => inner.Value.Watch(filter);

    private static IFileProvider FolderOrThrow(
        string folder, IWebHostEnvironment environment, IConfiguration configuration
    )
    {
        var places =
            new[] { environment.ContentRootPath, AppContext.BaseDirectory }
                .Select(place => Path.Combine(place, folder))
                .Select(Path.GetFullPath)
                .ToArray();
        RefuseAppFolder(folder, environment.ContentRootPath, places);
        var isWebRoot = places[0] == WebRoot(environment);
        if (isWebRoot && HasWebRoot(environment) is false && places.Any(Directory.Exists) is false)
            StaticWebAssetsLoader.UseStaticWebAssets(environment, configuration);
        return
            isWebRoot && HasWebRoot(environment)
                ? environment.WebRootFileProvider
                : PhysicalFolderOrThrow(folder, environment, places);
    }

    private static PhysicalFileProvider PhysicalFolderOrThrow(
        string folder, IWebHostEnvironment environment, string[] places
    ) =>
        places.Any(Directory.Exists)
            ? new PhysicalFileProvider(places.First(Directory.Exists))
            : throw new InvalidOperationException(
                $"The app has {nameof(StaticFiles)} and no folder {folder} in {environment.ContentRootPath}, "
                + $"in {AppContext.BaseDirectory} or in the project {environment.ApplicationName}. "
                + "If a tool builds the folder, run it before the app starts. A project with Microsoft.NET.Sdk.Web brings its "
                + "wwwroot along, and any other folder has to be copied."
            );

    private static void RefuseAppFolder(string folder, string contentRoot, string[] places)
    {
        if (places.Any(place => IsInside(contentRoot, place) || IsInside(AppContext.BaseDirectory, place)))
            throw new InvalidOperationException(
                $"The {nameof(StaticFiles)} of the folder \"{folder}\" would show everyone the program and its settings. "
                + "Name a folder that only has files for everyone, such as wwwroot."
            );
    }

    private static bool IsInside(string inner, string outer) =>
        WithSeparator(inner)
            .StartsWith(
                WithSeparator(outer),
                StringComparison.OrdinalIgnoreCase
            );

    private static string WithSeparator(string folder) =>
        Path.EndsInDirectorySeparator(folder) ? folder : $"{folder}{Path.DirectorySeparatorChar}";

    private static string WebRoot(IWebHostEnvironment environment) =>
        Path.GetFullPath(
            Path.Combine(
                environment.ContentRootPath,
                string.IsNullOrEmpty(environment.WebRootPath) ? "wwwroot" : environment.WebRootPath
            )
        );

    private static bool HasWebRoot(IWebHostEnvironment environment) =>
        environment.WebRootFileProvider
            .GetDirectoryContents("")
            .Exists;
}
