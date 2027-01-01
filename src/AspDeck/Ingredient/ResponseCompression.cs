using System.IO.Compression;
using AspDeck.Feature;
using AspDeck.Route;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that compresses text and JSON over HTTP for browsers that ask for it.
/// </summary>
// Without an HttpsCompression, no answer is compressed over HTTPS, not even a file. Routes in an Uncompressed and the
// answer of an OnError are never compressed. It throws during configuration if the app has another one.
public sealed class ResponseCompression(params IFeature<ResponseCompressionOptions>[] features) : IngredientEnvelope(
    new OnePerPurposeIngredient(
        "compression",
        nameof(ResponseCompression),
        new AsIngredient(
            builder =>
                builder.Services
                    .Configure<BrotliCompressionProviderOptions>(options => options.Level = CompressionLevel.Optimal)
                    .Configure<GzipCompressionProviderOptions>(options => options.Level = CompressionLevel.Optimal)
                    .AddResponseCompression(options => SetOptions(options, features, builder.Environment)),
            Place.Compression,
            AddCompression
        )
    )
)
{
    private readonly IFeature<ResponseCompressionOptions>[] features = features;

    /// <summary>
    /// The given compression with more features.
    /// </summary>
    public ResponseCompression(
        ResponseCompression compression,
        params IFeature<ResponseCompressionOptions>[] features
    ) : this(
        [.. compression.features, .. features]
    )
    { }

    private static void SetOptions(
        ResponseCompressionOptions options,
        IFeature<ResponseCompressionOptions>[] features,
        IHostEnvironment environment
    )
    {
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
            new HttpsSkippingCompressionProvider(
                app.Services
                    .GetRequiredService<IOptions<ResponseCompressionOptions>>()
                    .Value,
                new RouteAskingCompressionProvider(
                    new HeaderChangingCompressionProvider(app.Services.GetRequiredService<IResponseCompressionProvider>())
                )
            )
        );

    private sealed class HttpsSkippingCompressionProvider(
        ResponseCompressionOptions options,
        IResponseCompressionProvider inner
    ) : IResponseCompressionProvider
    {
        public ICompressionProvider? GetCompressionProvider(HttpContext context) =>
            inner.GetCompressionProvider(context);

        public bool ShouldCompressResponse(HttpContext context) =>
            (options.EnableForHttps || context.Request.IsHttps is false)
            && inner.ShouldCompressResponse(context);

        public bool CheckRequestAcceptsCompression(HttpContext context) =>
            inner.CheckRequestAcceptsCompression(context);
    }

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

/// <summary>
/// Smarts that set an option of a compression.
/// </summary>
public static partial class ResponseCompressionSmarts
{
    /// <summary>
    /// Compression that works over HTTPS too.
    /// </summary>
    // If a compressed answer also repeats text from its request, its length can give away its secrets.
    public static ResponseCompression AlsoOverHttps(this ResponseCompression compression) =>
        new ResponseCompression(compression, new HttpsCompression());
}
