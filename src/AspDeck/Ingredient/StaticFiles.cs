using AspDeck.Feature;
using AspDeck.Request;
using AspDeck.Route;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace AspDeck.Ingredient;

/// <summary>
/// Files of a folder below a path, open to everyone.
/// </summary>
// Each time a browser uses a file, it asks whether the file is still the same, unless CachedFiles let it keep the file. A
// name that begins with a dot isn't served, except for the folder .well-known. FolderFileProvider finds the folder. If
// several StaticFiles fit a path, only the one with the longest path answers. It throws during configuration if the path
// doesn't begin with a slash, if there is no such folder, or if two StaticFiles have the same path. The app doesn't start if
// a file answers the path of a GET route without parameters.
public sealed class StaticFiles(
    string path, string folder, params IFeature<StaticFileOptions>[] features
) : IngredientEnvelope(
    new OnePerPurposeIngredient(
        $"files below /{path.Trim('/').ToLowerInvariant()}",
        nameof(StaticFiles),
        new AsIngredient(
            builder =>
            {
                var requestPath =
                    new NormalizedPaths(path)
                        .Single();
                builder.Services.AddKeyedSingleton(
                    typeof(StaticFiles),
                    (services, _) =>
                        new ServedFolder(
                            requestPath,
                            folder,
                            new FolderFileProvider(
                                folder,
                                services.GetRequiredService<IWebHostEnvironment>(),
                                services.GetRequiredService<IConfiguration>()
                            )
                        )
                );
            },
            Place.Files,
            app =>
            {
                var folders =
                    app.Services
                        .GetKeyedServices<ServedFolder>(typeof(StaticFiles))
                        .ToArray();
                var served =
                    folders.Single(other =>
                        other.Path == new NormalizedPaths(path)
                            .Single()
                    );
                RefuseMissingFolder(served);
                var deeperPaths =
                    new DeeperPaths(
                        served.Path,
                        folders.Select(other => other.Path)
                    ).ToArray();
                var options = Options(served, features, app.Environment);
                app.UseWhen(
                    request => IsOpen(request.Request.Path, served.Path, deeperPaths),
                    files => files.UseFileServer(options)
                );
                app.Use(next =>
                {
                    RefuseHiddenRoute(
                        app,
                        served,
                        file =>
                            IsOpen(file, served.Path, deeperPaths)
                            && IsServed(file, options.StaticFileOptions)
                    );
                    return next;
                });
            }
        )
    )
)
{
    private readonly string path = path;

    private readonly string folder = folder;

    private readonly IFeature<StaticFileOptions>[] features = features;

    /// <summary>
    /// The given static files with further features.
    /// </summary>
    public StaticFiles(StaticFiles files, params IFeature<StaticFileOptions>[] features) : this(
        files.path,
        files.folder,
        [.. files.features, .. features]
    )
    { }

    private static FileServerOptions Options(
        ServedFolder folder, IFeature<StaticFileOptions>[] features, IHostEnvironment environment
    )
    {
        var options =
            new FileServerOptions
            {
                DefaultFilesOptions = { DefaultFileNames = ["index.html"] },
                FileProvider = folder.Files,
                RequestPath = folder.Path
            };
        new JoinedFeature<StaticFileOptions>([new RevalidatedFiles(), .. features])
            .Configure(options.StaticFileOptions, environment);
        return options;
    }

    private static void RefuseMissingFolder(ServedFolder folder) => folder.Files.GetDirectoryContents("");

    private static void RefuseHiddenRoute(WebApplication app, ServedFolder folder, Func<string, bool> isServed)
    {
        foreach (var hidden in
            new FileHiddenRoutes(
                app.Services
                    .GetRequiredService<EndpointDataSource>()
                    .Endpoints,
                isServed
            ).Take(1)
        )
            throw new InvalidOperationException(
                $"The file {folder.Name}{NameInFolder(hidden.File, folder)} answers GET {hidden.Path} "
                + $"ahead of the route GET {hidden.Path}. Name another path for the route, or rename the file."
            );
    }

    private static string NameInFolder(string file, ServedFolder folder) =>
        file[$"{folder.Path.Value}".Length..];

    private static bool IsOpen(PathString file, PathString path, PathString[] deeperPaths) =>
        file.StartsWithSegments(path)
        && deeperPaths.Any(deeper => file.StartsWithSegments(deeper)) is false
        && HasHiddenPart(file) is false
        && HasOneSpelling(file);

    private static bool IsServed(string file, StaticFileOptions options) =>
        options.FileProvider is IFileProvider folder
        && new PathString(file)
            .StartsWithSegments(options.RequestPath, out var name)
        && folder
            .GetFileInfo($"{name.Value}")
            .Exists
        && HasServedEnding(file, options);

    private static bool HasServedEnding(string file, StaticFileOptions options)
    {
        var endings =
            options.ContentTypeProvider is IContentTypeProvider given
                ? given
                : new FileExtensionContentTypeProvider();
        return options.ServeUnknownFileTypes || endings.TryGetContentType(file, out var _);
    }

    private static bool HasOneSpelling(PathString path) =>
        $"{path.Value}".Contains("//") is false
        && $"{path.Value}".Contains('\\') is false;

    private static bool HasHiddenPart(PathString path) =>
        path.HasValue
        && path.Value
            .Split('/', '\\')
            .Any(part => part.StartsWith('.') && part != ".well-known");
}

/// <summary>
/// Smarts that set an option of static files.
/// </summary>
public static partial class StaticFilesSmarts
{
    /// <summary>
    /// Static files that a browser keeps for the given time if they are below the path.
    /// </summary>
    public static StaticFiles Cached(this StaticFiles files, string path, TimeSpan span) =>
        new StaticFiles(files, new CachedFiles(path, span));
}
