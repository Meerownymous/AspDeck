using AspDeck.Feature;
using AspDeck.Route;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.StaticWebAssets;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace AspDeck.Ingredient;

/// <summary>
/// Files in the folder wwwroot, open to everyone.
/// </summary>
// Each time a browser uses a file, it asks whether the file is still the same, unless CachedFiles let it keep the file. A
// name that begins with a dot isn't served, except for the folder .well-known. It looks for the folder where the app runs,
// next to its program, and in the project it was built from. It throws during configuration if there is no such folder, or
// if the app has a second StaticFiles. The app doesn't start if a file answers the path of a GET route without parameters.
public sealed class StaticFiles(params IFeature<StaticFileOptions>[] features) : IngredientEnvelope(
    new OnePerPurposeIngredient(
        "files of wwwroot",
        nameof(StaticFiles),
        new AsIngredient(
            builder => builder.Services.AddKeyedSingleton<string>(typeof(StaticFiles), FOLDER),
            Place.Files,
            app =>
            {
                SetFolderOrThrow(app);
                var options = Options(features, app.Environment);
                app.UseWhen(
                    request => HasHiddenPart(request.Request.Path) is false,
                    files => files.UseFileServer(options)
                );
                app.Use(next =>
                {
                    RefuseHiddenRoute(app, options.StaticFileOptions);
                    return next;
                });
            }
        )
    )
)
{
    private const string FOLDER = "wwwroot";

    private readonly IFeature<StaticFileOptions>[] features = features;

    /// <summary>
    /// The given static files with further features.
    /// </summary>
    public StaticFiles(StaticFiles files, params IFeature<StaticFileOptions>[] features) : this(
        [.. files.features, .. features]
    )
    { }

    private static FileServerOptions Options(IFeature<StaticFileOptions>[] features, IHostEnvironment environment)
    {
        var options = new FileServerOptions { DefaultFilesOptions = { DefaultFileNames = ["index.html"] } };
        new JoinedFeature<StaticFileOptions>([new RevalidatedFiles(), .. features])
            .Configure(options.StaticFileOptions, environment);
        return options;
    }

    private static void RefuseHiddenRoute(WebApplication app, StaticFileOptions options)
    {
        foreach (
            var hidden in
            new FileHiddenRoutes(
                app.Services
                    .GetRequiredService<EndpointDataSource>()
                    .Endpoints,
                file => IsServed(file, options, app.Environment.WebRootFileProvider)
            ).Take(1)
        )
            throw new InvalidOperationException(
                $"The file {FOLDER}{hidden.File} answers GET {hidden.Path} ahead of the route GET {hidden.Path}. "
                + "Name another path for the route, or rename the file."
            );
    }

    private static bool IsServed(string file, StaticFileOptions options, IFileProvider folder)
    {
        var ownFolder = options.FileProvider is IFileProvider given ? given : folder;
        var path = new PathString(file);
        return
            HasHiddenPart(file) is false
            && path.StartsWithSegments(options.RequestPath, out var name)
            && ownFolder
                .GetFileInfo($"{name.Value}")
                .Exists
            && HasServedEnding(file, options);
    }

    private static bool HasServedEnding(string file, StaticFileOptions options)
    {
        var endings =
            options.ContentTypeProvider is IContentTypeProvider given
                ? given
                : new FileExtensionContentTypeProvider();
        return options.ServeUnknownFileTypes || endings.TryGetContentType(file, out var _);
    }

    private static bool HasHiddenPart(PathString path) =>
        path.HasValue
        && path.Value
            .Split('/', '\\')
            .Any(part => part.StartsWith('.') && part != ".well-known");

    private static void SetFolderOrThrow(WebApplication app)
    {
        var programFolder = Path.Combine(AppContext.BaseDirectory, FOLDER);
        if (HasFolder(app.Environment) is false && Directory.Exists(programFolder))
            app.Environment.WebRootFileProvider = new PhysicalFileProvider(programFolder);
        if (HasFolder(app.Environment) is false)
            StaticWebAssetsLoader.UseStaticWebAssets(app.Environment, app.Configuration);
        if (HasFolder(app.Environment) is false)
            throw new InvalidOperationException(
                $"The app has {nameof(StaticFiles)} and no folder {FOLDER} in {app.Environment.ContentRootPath}, "
                + $"in {AppContext.BaseDirectory} or in the project {app.Environment.ApplicationName}. "
                + "A project with Microsoft.NET.Sdk.Web brings its folder along, and any other has to copy it."
            );
    }

    private static bool HasFolder(IWebHostEnvironment environment) =>
        environment.WebRootFileProvider
            .GetDirectoryContents("")
            .Exists;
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
