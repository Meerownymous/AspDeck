using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Ingredient;

/// <summary>
/// Page index.html for each GET of a path without a route, open to everyone.
/// </summary>
// A path of a file, such as /app.js, and a name that begins with a dot still get 404.
// It throws as it is configured if the app has no StaticFiles, or if their folder has no index.html.
public sealed class FallbackPage : IngredientEnvelope
{
    private const string PAGE = "index.html";

    /// <summary>
    /// Page of the folder that StaticFiles serve.
    /// </summary>
    public FallbackPage() : this(
        new Endpoint(default, new EndpointMetadataCollection(new AllowAnonymousAttribute()), PAGE)
    )
    { }

    private FallbackPage(Endpoint page) : base(
        new JoinedIngredient(
            new AsIngredient(
                Place.BeforeLogin,
                app =>
                {
                    RefuseMissingFiles(app);
                    RefuseMissingPage(app);
                    app.Use((request, next) =>
                    {
                        if (IsForPage(request))
                            request.SetEndpoint(page);
                        return next(request);
                    });
                }
            ),
            new AsIngredient(
                Place.Routes,
                app => app.UseWhen(request => request.GetEndpoint() == page, ServePage)
            )
        )
    )
    { }

    private static bool IsForPage(HttpContext request) =>
        (HttpMethods.IsGet(request.Request.Method) || HttpMethods.IsHead(request.Request.Method))
        && request.GetEndpoint() is not Endpoint
        && CanBeFile($"{request.Request.Path.Value}") is false;

    private static bool CanBeFile(string path) =>
        path.Contains("/.")
        || Path.GetFileName(path)
            .Contains('.');

    private static void ServePage(IApplicationBuilder files)
    {
        files.Use(async (HttpContext request, RequestDelegate next) =>
            {
                var askedPath = request.Request.Path;
                request.Request.Path = $"/{PAGE}";
                try
                {
                    await next(request);
                }
                finally
                {
                    request.Request.Path = askedPath;
                }
            }
        );
        files.UseStaticFiles();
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
