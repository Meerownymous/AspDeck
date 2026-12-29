using System.IO.Compression;
using AspDeck.Feature;
using AspDeck.Route;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Net.Http.Headers;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that compresses text and JSON for browsers that ask for it, also over HTTPS.
/// </summary>
// An answer gives a secret away by its length if it also repeats text of the request.
// Routes in an Uncompressed stay plain.
// It throws as it is configured if the app has another one.
public sealed class ResponseCompression(params IFeature<ResponseCompressionOptions>[] features) : IngredientEnvelope(
    new OnePerPurposeIngredient(
        "compression",
        nameof(ResponseCompression),
        new JoinedIngredient(
            new AsIngredient(
                builder =>
                    builder.Services
                        .Configure<BrotliCompressionProviderOptions>(options => options.Level = CompressionLevel.Optimal)
                        .Configure<GzipCompressionProviderOptions>(options => options.Level = CompressionLevel.Optimal)
                        .AddResponseCompression(options => SetOptions(options, features, builder.Environment)),
                Place.ErrorCompression,
                AddCompression
            ),
            new AsIngredient(Place.Compression, AddCompression)
        )
    )
)
{
    private static void SetOptions(
        ResponseCompressionOptions options,
        IFeature<ResponseCompressionOptions>[] features,
        IHostEnvironment environment
    )
    {
        options.EnableForHttps = true;
        options.MimeTypes =
        [
            .. ResponseCompressionDefaults.MimeTypes,
            "text/*",
            "application/problem+json",
            "application/manifest+json",
            "image/svg+xml"
        ];
        options.ExcludedMimeTypes = ["text/event-stream"];
        new JoinedFeature<ResponseCompressionOptions>(features)
            .Configure(options, environment);
    }

    private static void AddCompression(WebApplication app) =>
        app.UseMiddleware<ResponseCompressionMiddleware>(
            new RouteAskingCompressionProvider(
                new HeaderChangingCompressionProvider(app.Services.GetRequiredService<IResponseCompressionProvider>())
            )
        );

    private sealed class RouteAskingCompressionProvider(
        IResponseCompressionProvider inner
    ) : IResponseCompressionProvider
    {
        public ICompressionProvider? GetCompressionProvider(HttpContext context) =>
            inner.GetCompressionProvider(context);

        public bool ShouldCompressResponse(HttpContext context) =>
            new[] { context.GetEndpoint(), context.Features.Get<IExceptionHandlerFeature>()?.Endpoint }
                .OfType<Endpoint>()
                .SelectMany(route => route.Metadata.GetOrderedMetadata<CompressionRule>())
                .All(rule => rule.AllowsCompression)
            && inner.ShouldCompressResponse(context);

        public bool CheckRequestAcceptsCompression(HttpContext context) =>
            inner.CheckRequestAcceptsCompression(context);
    }

    private sealed class HeaderChangingCompressionProvider(
        IResponseCompressionProvider inner
    ) : IResponseCompressionProvider
    {
        public ICompressionProvider? GetCompressionProvider(HttpContext context)
        {
            var compression = inner.GetCompressionProvider(context);
            if (compression is ICompressionProvider)
                context.Response
                    .Headers
                    .Remove(HeaderNames.AcceptRanges);
            return compression;
        }

        public bool ShouldCompressResponse(HttpContext context) => inner.ShouldCompressResponse(context);

        public bool CheckRequestAcceptsCompression(HttpContext context) => true;
    }
}
