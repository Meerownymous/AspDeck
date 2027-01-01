using AspDeck.Feature;
using AspDeck.Route;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using AnswersByPath = System.Collections.Generic.IList<(
    Microsoft.AspNetCore.Http.PathString Path,
    Microsoft.AspNetCore.Http.IResult Answer
)>;

namespace AspDeck.Ingredient;

/// <summary>
/// Page index.html for every GET request to a path without a route, open to everyone.
/// </summary>
// The path of a file, such as /app.js, and a name that begins with a dot still get 404. Below an ExceptedPath, every HTTP
// method gets the result of that path. If two of them fit, the last one wins. It throws during configuration if the app has
// no StaticFiles, if their folder has no index.html, or if the app has a second FallbackPage.
public sealed class FallbackPage : IngredientEnvelope
{
    private const string PAGE = "index.html";

    private readonly IFeature<AnswersByPath>[] features;

    /// <summary>
    /// Page from the folder that StaticFiles serve.
    /// </summary>
    public FallbackPage(params IFeature<AnswersByPath>[] features) : this(
        new Endpoint(default, new EndpointMetadataCollection(new AllowAnonymousAttribute()), PAGE),
        features
    )
    { }

    /// <summary>
    /// The given page with more features.
    /// </summary>
    public FallbackPage(FallbackPage page, params IFeature<AnswersByPath>[] features) : this(
        [.. page.features, .. features]
    )
    { }

    private FallbackPage(Endpoint page, IFeature<AnswersByPath>[] features) : base(
        new OnePerPurposeIngredient(
            "page for unknown paths",
            nameof(FallbackPage),
            new JoinedIngredient(
                new AsIngredient(
                    Place.BeforeLogin,
                    app =>
                    {
                        RefuseMissingFiles(app);
                        RefuseMissingPage(app);
                        ChooseAnswer(
                            app,
                            page,
                            Exceptions(features, page, app.Environment)
                        );
                    }
                ),
                new AsIngredient(
                    Place.Routes,
                    app =>
                    {
                        app.UseWhen(request => request.GetEndpoint() == page, ServePage);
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
        this.features = features;
    }

    private static (PathString Path, Endpoint Answer)[] Exceptions(
        IFeature<AnswersByPath>[] features,
        Endpoint page,
        IHostEnvironment environment
    )
    {
        var exceptions = new List<(PathString Path, IResult Answer)>();
        new JoinedFeature<AnswersByPath>(features)
            .Configure(exceptions, environment);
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
        Endpoint page,
        (PathString Path, Endpoint Answer)[] exceptions
    ) =>
        app.Use((request, next) =>
        {
            if (request.GetEndpoint() is not Endpoint)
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

    private static bool IsForPage(HttpContext request) =>
        (HttpMethods.IsGet(request.Request.Method) || HttpMethods.IsHead(request.Request.Method))
        && CanBeFile($"{request.Request.Path.Value}") is false;

    private static bool CanBeFile(string path) =>
        path.Contains("/.")
        || Path.GetFileName(path)
            .Contains('.');

    private static void ServePage(IApplicationBuilder files)
    {
        files.Use(async (HttpContext request, RequestDelegate next) =>
            {
                var pathSnapshot = request.Request.Path;
                request.Request.Path = $"/{PAGE}";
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
        var options = new StaticFileOptions();
        new RevalidatedFiles()
            .Configure(
                options,
                files.ApplicationServices.GetRequiredService<IHostEnvironment>()
            );
        files.UseStaticFiles(options);
    }

    private static void RefuseMissingFiles(WebApplication app)
    {
        if (
            app.Services
                .GetKeyedServices<string>(typeof(StaticFiles))
                .Any() is false
        )
            throw new InvalidOperationException(
                $"The app has a {nameof(FallbackPage)} and no {nameof(StaticFiles)}. Add {nameof(StaticFiles)} to it."
            );
    }

    private static void RefuseMissingPage(WebApplication app)
    {
        if (
            app.Environment
                .WebRootFileProvider
                .GetFileInfo(PAGE)
                .Exists is false
        )
            throw new InvalidOperationException(
                $"The app has a {nameof(FallbackPage)}, and the folder of its {nameof(StaticFiles)} has no {PAGE}."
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
