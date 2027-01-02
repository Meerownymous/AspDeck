using AspDeck.Feature;
using AspDeck.Request;
using AspDeck.Route;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using AnswersByPath = System.Collections.Generic.IList<(
    Microsoft.AspNetCore.Http.PathString Path,
    Microsoft.AspNetCore.Http.IResult Answer
)>;

namespace AspDeck.Ingredient;

/// <summary>
/// Page for every GET request below a path that has no route, open to everyone.
/// </summary>
// The path of a file, such as /app.js, and a name that begins with a dot still get 404. Below an ExceptedPath, every HTTP
// method gets the result of that path. If two of them fit, the last one wins. If several FallbackPage fit a path, only the
// one with the longest path answers. The file is in the folder of the StaticFiles that serve the path of the page, or else
// of the only StaticFiles that have such a file. It throws during configuration if the path doesn't begin with a slash, if
// there is no such file, if an ExceptedPath isn't below the path, or if two FallbackPage have the same path.
public sealed class FallbackPage : IngredientEnvelope
{
    private readonly string path;

    private readonly string file;

    private readonly IFeature<AnswersByPath>[] features;

    /// <summary>
    /// Page from a file in the folder that StaticFiles serve.
    /// </summary>
    public FallbackPage(string path, string file, params IFeature<AnswersByPath>[] features) : this(
        path,
        file,
        new Endpoint(default, new EndpointMetadataCollection(new AllowAnonymousAttribute()), file),
        features
    )
    { }

    /// <summary>
    /// The given page with more features.
    /// </summary>
    public FallbackPage(FallbackPage page, params IFeature<AnswersByPath>[] features) : this(
        page.path,
        page.file,
        [.. page.features, .. features]
    )
    { }

    private FallbackPage(string path, string file, Endpoint page, IFeature<AnswersByPath>[] features) : base(
        new OnePerPurposeIngredient(
            $"page for unknown paths below /{path.Trim('/').ToLowerInvariant()}",
            nameof(FallbackPage),
            new JoinedIngredient(
                new AsIngredient(
                    builder =>
                        builder.Services.AddKeyedSingleton<object>(
                            typeof(FallbackPage),
                            new NormalizedPaths(path)
                                .Single()
                        ),
                    Place.BeforeLogin,
                    app =>
                    {
                        RefuseUselessPage(path, file, app.Services);
                        ChooseAnswer(
                            app,
                            path,
                            page,
                            Exceptions(path, features, page, app.Environment)
                        );
                    }
                ),
                new AsIngredient(
                    Place.Routes,
                    app =>
                    {
                        app.UseWhen(
                            request => request.GetEndpoint() == page,
                            files => ServePage(files, path, file)
                        );
                        app.Use((HttpContext request, RequestDelegate next) =>
                            request.GetEndpoint() is { RequestDelegate: RequestDelegate answer } endpoint
                            && endpoint.Metadata == page.Metadata
                                ? answer(request)
                                : next(request)
                        );
                    }
                )
            )
        )
    )
    {
        this.path = path;
        this.file = file;
        this.features = features;
    }

    private static (PathString Path, Endpoint Answer)[] Exceptions(
        string path,
        IFeature<AnswersByPath>[] features,
        Endpoint page,
        IHostEnvironment environment
    )
    {
        var exceptions = new List<(PathString Path, IResult Answer)>();
        new JoinedFeature<AnswersByPath>(features)
            .Configure(exceptions, environment);
        var ownPath =
            new NormalizedPaths(path)
                .Single();
        foreach (var exception in
            exceptions.Where(exception => exception.Path.StartsWithSegments(ownPath) is false)
        )
            throw new InvalidOperationException(
                $"The {nameof(FallbackPage)} of {path} excepts {exception.Path}, which isn't below {path}. "
                + "Remove the exception, because the page never answers there."
            );
        return
        [
            .. exceptions.Select(exception =>
                (
                    exception.Path,
                    new Endpoint(
                        new ProblemCopyingResult(exception.Answer).ExecuteAsync,
                        page.Metadata,
                        $"{nameof(ExceptedPath)} {exception.Path}"
                    )
                )
            )
        ];
    }

    private static void ChooseAnswer(
        WebApplication app,
        string path,
        Endpoint page,
        (PathString Path, Endpoint Answer)[] exceptions
    )
    {
        var ownPath =
            new NormalizedPaths(path)
                .Single();
        var deeperPaths =
            new DeeperPaths(
                ownPath,
                app.Services
                    .GetKeyedServices<object>(typeof(FallbackPage))
                    .OfType<PathString>()
            ).ToArray();
        app.Use((request, next) =>
        {
            if (request.GetEndpoint() is not Endpoint
                && request.Request.Path.StartsWithSegments(ownPath)
                && deeperPaths.Any(deeper => request.Request.Path.StartsWithSegments(deeper)) is false
            )
            {
                var answer =
                    exceptions
                        .Where(exception => request.Request.Path.StartsWithSegments(exception.Path))
                        .Select(exception => exception.Answer)
                        .LastOrDefault(page);
                if (answer != page || IsForPage(request))
                    request.SetEndpoint(answer);
            }
            return next(request);
        });
    }

    private static bool IsForPage(HttpContext request) =>
        (HttpMethods.IsGet(request.Request.Method) || HttpMethods.IsHead(request.Request.Method))
        && CanBeFile($"{request.Request.Path.Value}") is false;

    private static bool CanBeFile(string path) =>
        path.Contains("/.")
        || Path.GetFileName(path)
            .Contains('.');

    private static void ServePage(IApplicationBuilder files, string path, string file)
    {
        files.Use(async (HttpContext request, RequestDelegate next) =>
            {
                var pathSnapshot = request.Request.Path;
                request.Request.Path = $"/{file.TrimStart('/')}";
                try
                {
                    await next(request);
                }
                finally
                {
                    request.Request.Path = pathSnapshot;
                }
            }
        );
        var options =
            new StaticFileOptions
            {
                FileProvider =
                    Folders(path, file, files.ApplicationServices)
                        .Single()
                        .Files
            };
        new RevalidatedFiles()
            .Configure(
                options,
                files.ApplicationServices.GetRequiredService<IHostEnvironment>()
            );
        files.UseStaticFiles(options);
    }

    private static void RefuseUselessPage(string path, string file, IServiceProvider services)
    {
        if (services
                .GetKeyedServices<ServedFolder>(typeof(StaticFiles))
                .Any() is false
        )
            throw new InvalidOperationException(
                $"The app has a {nameof(FallbackPage)} and no {nameof(StaticFiles)}. Add {nameof(StaticFiles)} to it."
            );
        if (new FileExtensionContentTypeProvider()
                .TryGetContentType(file, out var _) is false
        )
            throw new InvalidOperationException(
                $"The {nameof(FallbackPage)} of {path} has the file {file}, and a browser can't show a file with this ending."
            );
        var folders =
            Folders(path, file, services)
                .ToArray();
        if (folders.Length != 1)
            throw new InvalidOperationException(
                folders.Length == 0
                    ? $"The app has a {nameof(FallbackPage)} of {path}, and the folder of its {nameof(StaticFiles)} has no {file}."
                    : $"The app has a {nameof(FallbackPage)} of {path}, and several {nameof(StaticFiles)} have the file {file}: "
                        + $"{string.Join(", ", folders.Select(folder => folder.Name))}. Add {nameof(StaticFiles)} for {path}."
            );
    }

    private static IEnumerable<ServedFolder> Folders(string path, string file, IServiceProvider services)
    {
        var ownPath =
            new NormalizedPaths(path)
                .Single();
        var all =
            services.GetKeyedServices<ServedFolder>(typeof(StaticFiles))
                .ToArray();
        var around =
            all.Where(folder => ownPath.StartsWithSegments(folder.Path))
                .OrderByDescending(folder => $"{folder.Path.Value}".Length)
                .Take(1)
                .ToArray();
        return all
            .Where(folder => around.Length == 0 || around.Contains(folder))
            .Where(folder =>
                folder.Files
                    .GetFileInfo(file)
                    .Exists
            );
    }
}

/// <summary>
/// Smarts that set an option of a fallback page.
/// </summary>
public static partial class FallbackPageSmarts
{
    /// <summary>
    /// Fallback page that still answers 404 to unknown paths below the given one.
    /// </summary>
    public static FallbackPage Except(this FallbackPage page, string path) =>
        new FallbackPage(page, new ExceptedPath(path));

    /// <summary>
    /// Fallback page that gives the result for unknown paths below the given one.
    /// </summary>
    // The same result answers every request, so a stream doesn't work here.
    public static FallbackPage Except(this FallbackPage page, string path, IResult answer) =>
        new FallbackPage(page, new ExceptedPath(path, answer));
}
