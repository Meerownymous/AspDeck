using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.StaticWebAssets;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;

namespace AspDeck.Ingredient;

/// <summary>
/// Files of the folder wwwroot, open to everyone.
/// </summary>
// A name that begins with a dot stays closed, except for the folder .well-known.
// It looks where the app runs, beside its program, and in the project it was built from.
// It throws as it is configured if there is no such folder.
public sealed class StaticFiles() : IngredientEnvelope(
    new AsIngredient(
        builder => builder.Services.AddKeyedSingleton<string>(typeof(StaticFiles), FOLDER),
        Place.Files,
        app =>
        {
            SetFolderOrThrow(app);
            app.UseWhen(
                request => HasHiddenPart(request.Request.Path) is false,
                files => files.UseFileServer(
                    new FileServerOptions { DefaultFilesOptions = { DefaultFileNames = ["index.html"] } }
                )
            );
        }
    )
)
{
    private const string FOLDER = "wwwroot";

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
