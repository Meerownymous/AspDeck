using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Feature;
using AspDeck.Tests.Host;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Tonga.IO;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class ResponseCompressionTests
{
    [Theory]
    [InlineData("gzip, deflate, br, zstd", "br")]
    [InlineData("gzip", "gzip")]
    [InlineData("br;q=0, gzip", "gzip")]
    [InlineData("br;q=0.2, gzip;q=0.8", "gzip")]
    [InlineData("*", "br")]
    [InlineData("", "plain")]
    [InlineData("identity", "plain")]
    [InlineData("zstd", "plain")]
    [InlineData("br;q=0, gzip;q=0", "plain")]
    public async Task TakesEncodingOfBrowser(string acceptedEncodings, string encoding)
    {
        using var app =
            new TestedApp(
                new ResponseCompression(),
                new Routes(new Get("/orders", () => "Green tea"))
            );
        await app.StartAsync();

        Assert.Equal(
            new Answer(HttpStatusCode.OK, $"{encoding}: Green tea"),
            await new EncodingTellingAnswers(acceptedEncodings, app)
                .Answer("http://shop.example/orders")
        );
    }

    [Theory]
    [InlineData("orders")]
    [InlineData("shop.js")]
    [InlineData("unknown")]
    [InlineData("failing")]
    public async Task LeavesEveryAnswerOverHttpsPlain(string path)
    {
        using var folder = new TempDirectory();
        using var app =
            new FrontendApp(
                folder,
                [("wwwroot/index.html", "Tea"), ("wwwroot/shop.js", "Tea")],
                new ResponseCompression(),
                new StaticFiles(),
                new FallbackPage(),
                new OnError(_ => Results.Text("Tea")),
                new Routes(
                    new Get("/orders", () => "Tea"),
                    new Get("/failing", string () => throw new InvalidOperationException("No tea"))
                )
            );
        await app.StartAsync();

        Assert.Equal(
            "plain: Tea",
            (
                await new EncodingTellingAnswers("br", app)
                    .Answer($"https://shop.example/{path}")
            ).Body
        );
    }

    [Theory]
    [InlineData("https", "plain")]
    [InlineData("http", "br")]
    public async Task CountsProtocolOfVisitorBehindProxy(string scheme, string encoding)
    {
        var answers = new List<string>();
        foreach (
            var ingredients in
            new IIngredient[] { new ReverseProxy("10.0.0.4"), new UncheckedReverseProxy() }
                .SelectMany(proxy => new AllPermutations<IIngredient>(proxy, new ResponseCompression()))
        )
        {
            using var app =
                new TestedApp(
                    new ProxiedRequests(),
                    new JoinedIngredient(ingredients),
                    new Routes(new Get("/orders", () => "Green tea"))
                );
            await app.StartAsync();
            answers.Add(
                (
                    await new EncodingTellingAnswers("br", app)
                        .Answer($"{scheme}://shop.example/orders")
                ).Body
            );
        }

        Assert.Equal(
            Enumerable.Repeat($"{encoding}: Green tea", 4),
            answers
        );
    }

    [Fact]
    public async Task CompressesForVisitorOverHttpsBehindProxyIfAsked()
    {
        using var app =
            new TestedApp(
                new ProxiedRequests(),
                new ReverseProxy("10.0.0.4"),
                new ResponseCompression()
                    .AlsoOverHttps(),
                new Routes(new Get("/orders", () => "Green tea"))
            );
        await app.StartAsync();

        Assert.Equal(
            "br: Green tea",
            (
                await new EncodingTellingAnswers("br", app)
                    .Answer("https://shop.example/orders")
            ).Body
        );
    }

    [Fact]
    public async Task KeepsFeaturesOfCompressionItExtends()
    {
        using var app =
            new TestedApp(
                new ResponseCompression(
                    new ResponseCompression(new HttpsCompression()),
                    new JsonExcludingFeature()
                ),
                new Routes(
                    new Get("/orders", () => "Green tea"),
                    new Get("/teas", () => new[] { "Green" })
                )
            );
        await app.StartAsync();
        var answers = new EncodingTellingAnswers("br", app);
        var bodies = new List<string>();
        foreach (var path in new[] { "orders", "teas" })
            bodies.Add(
                (await answers.Answer($"https://shop.example/{path}")).Body
            );

        Assert.Equal(["br: Green tea", "plain: [\"Green\"]"], bodies);
    }

    [Fact]
    public async Task CompressesAllButErrorsInEveryOrder()
    {
        const int PERMUTATIONS_OF_FIVE = 5 * 4 * 3 * 2;
        using var folder = new TempDirectory();
        var texts = new List<string>();
        foreach (
            var ingredients in
            new AllPermutations<IIngredient>(
                new ResponseCompression()
                    .AlsoOverHttps(),
                new StaticFiles(),
                new FallbackPage(),
                new Routes(
                    new Get("/orders", () => "Green tea"),
                    new Get("/failing", string () => throw new InvalidOperationException("No tea"))
                ),
                new OnError(_ => Results.Text("Sorry"))
            )
        )
        {
            using var app =
                new FrontendApp(
                    folder,
                    [("wwwroot/index.html", "<h1>Tea</h1>"), ("wwwroot/shop.js", "order()")],
                    ingredients
                );
            await app.StartAsync();
            foreach (var path in new[] { "orders", "failing", "shop.js", "unknown" })
                texts.Add(
                    (
                        await new EncodingTellingAnswers("br", app)
                            .Answer($"https://shop.example/{path}")
                    ).Body
                );
        }

        Assert.Equal(
            Enumerable
                .Repeat<string[]>(
                    ["br: Green tea", "plain: Sorry", "br: order()", "br: <h1>Tea</h1>"],
                    PERMUTATIONS_OF_FIVE
                ).SelectMany(appTexts => appTexts),
            texts
        );
    }

    [Theory]
    [InlineData("shop.js", "br")]
    [InlineData("shop.css", "br")]
    [InlineData("shop.html", "br")]
    [InlineData("shop.json", "br")]
    [InlineData("shop.webmanifest", "br")]
    [InlineData("shop.wasm", "br")]
    [InlineData("shop.js.map", "br")]
    [InlineData("robots.txt", "br")]
    [InlineData("orders.csv", "br")]
    [InlineData("sitemap.xml", "br")]
    [InlineData("tea.svg", "br")]
    [InlineData("tea.png", "plain")]
    [InlineData("tea.jpg", "plain")]
    [InlineData("tea.webp", "plain")]
    [InlineData("tea.woff2", "plain")]
    [InlineData("tea.mp4", "plain")]
    [InlineData("tea.pdf", "plain")]
    [InlineData("orders.zip", "plain")]
    [InlineData("orders.gz", "plain")]
    public async Task CompressesTextFilesAlone(string file, string encoding)
    {
        using var folder = new TempDirectory();
        using var app =
            new FrontendApp(
                folder,
                [($"wwwroot/{file}", "Green tea")],
                new StaticFiles(),
                new ResponseCompression()
            );
        await app.StartAsync();

        Assert.Equal(
            new Answer(HttpStatusCode.OK, $"{encoding}: Green tea"),
            await new EncodingTellingAnswers("br", app)
                .Answer($"/{file}")
        );
    }

    [Fact]
    public async Task CompressesJson()
    {
        using var app =
            new TestedApp(
                new ResponseCompression(),
                new Routes(
                    new Get("/teas", () => new[] { "Green", "Black" })
                )
            );
        await app.StartAsync();

        Assert.Equal(
            "br: [\"Green\",\"Black\"]",
            (
                await new EncodingTellingAnswers("br", app)
                    .Answer("/teas")
            ).Body
        );
    }

    [Fact]
    public async Task SendsBuiltInErrorPlainWithoutRestOfFailedAnswer()
    {
        using var app =
            new TestedApp(
                new ResponseCompression(),
                new Routes(
                    new Get("/failing", async (HttpResponse response) =>
                    {
                        response.ContentType = "text/plain";
                        await response.Body.WriteAsync("Green tea"u8.ToArray());
                        throw new InvalidOperationException("No tea");
                    })
                )
            );
        await app.StartAsync();
        var answer =
            await new EncodingTellingAnswers("br", app)
                .Answer("/failing");

        Assert.Equal(
            (HttpStatusCode.InternalServerError, "plain: {\"type\":"),
            (answer.Status, answer.Body[..15])
        );
    }

    [Theory]
    [InlineData("br", "/orders")]
    [InlineData("br", "/shop.js")]
    [InlineData("identity", "/orders")]
    [InlineData("", "/shop.js")]
    public async Task TellsCacheThatEncodingCounts(string acceptedEncodings, string path)
    {
        using var folder = new TempDirectory();
        using var app =
            new FrontendApp(
                folder,
                [("wwwroot/shop.js", "order()")],
                new ResponseCompression(),
                new StaticFiles(),
                new AllowedOrigins("https://www.shop.example"),
                new Routes(
                    new Get("/orders", () => "Green tea")
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.TryAddWithoutValidation("Accept-Encoding", acceptedEncodings);
        using var response = await client.GetAsync(path);

        Assert.Equal(["Accept-Encoding", "Origin"], response.Headers.Vary);
    }

    [Theory]
    [InlineData("br", new string[0])]
    [InlineData("identity", new[] { "bytes" })]
    public async Task OffersPartsOfPlainFileAlone(string acceptedEncodings, string[] ranges)
    {
        using var folder = new TempDirectory();
        using var app =
            new FrontendApp(
                folder,
                [("wwwroot/shop.js", "order()")],
                new ResponseCompression(),
                new StaticFiles()
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Add("Accept-Encoding", acceptedEncodings);
        using var response = await client.GetAsync("/shop.js");

        Assert.Equal(ranges, response.Headers.AcceptRanges);
    }

    [Fact]
    public async Task SendsUnchangedFileOnce()
    {
        using var folder = new TempDirectory();
        using var app =
            new FrontendApp(
                folder,
                [("wwwroot/shop.js", "order()")],
                new ResponseCompression(),
                new StaticFiles()
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Add("Accept-Encoding", "br");
        using var first = await client.GetAsync("/shop.js");
        client.DefaultRequestHeaders.Add("If-None-Match", $"{first.Headers.ETag}");
        using var second = await client.GetAsync("/shop.js");

        Assert.Equal(
            (HttpStatusCode.NotModified, ""),
            (second.StatusCode, await second.Content.ReadAsStringAsync())
        );
    }

    [Fact]
    public async Task SendsPartOfFilePlain()
    {
        using var folder = new TempDirectory();
        using var app =
            new FrontendApp(
                folder,
                [("wwwroot/shop.js", "order()")],
                new ResponseCompression(),
                new StaticFiles()
            );
        await app.StartAsync();

        Assert.Equal(
            new Answer(HttpStatusCode.PartialContent, "plain: rder"),
            await new EncodingTellingAnswers("br", app)
                .Answer(
                    new HttpRequestMessage(HttpMethod.Get, "/shop.js")
                    {
                        Headers = { Range = new RangeHeaderValue(1, 4) }
                    }
                )
        );
    }

    [Fact]
    public async Task AnswersHeadAsGet()
    {
        using var folder = new TempDirectory();
        using var app =
            new FrontendApp(
                folder,
                [("wwwroot/shop.js", "order()")],
                new ResponseCompression(),
                new StaticFiles()
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Add("Accept-Encoding", "br");
        using var get = await client.GetAsync("/shop.js");
        using var head = await client.SendAsync(new HttpRequestMessage(HttpMethod.Head, "/shop.js"));

        Assert.Equal($"{get.Headers}{get.Content.Headers}", $"{head.Headers}{head.Content.Headers}");
    }

    [Fact]
    public async Task LeavesAnswerCompressedByRouteAlone()
    {
        using var app =
            new TestedApp(
                new ResponseCompression(),
                new Routes(
                    new Get("/orders", (HttpResponse response) =>
                    {
                        response.Headers.ContentEncoding = "zstd";
                        return "Green tea";
                    })
                )
            );
        await app.StartAsync();

        Assert.Equal(
            new Answer(HttpStatusCode.OK, "zstd: Green tea"),
            await new EncodingTellingAnswers("br, zstd", app)
                .Answer("/orders")
        );
    }

    [Fact]
    public async Task SendsFlushedPartOfStreamAtOnce()
    {
        var firstPartRead = new TaskCompletionSource();
        using var app =
            new TestedApp(
                new ResponseCompression(),
                new Routes(
                    new Get("/orders", async (HttpResponse response) =>
                    {
                        response.ContentType = "text/plain";
                        await response.WriteAsync("Green tea");
                        await response.Body.FlushAsync();
                        await firstPartRead.Task;
                        await response.WriteAsync(", black tea");
                    })
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Add("Accept-Encoding", "br");
        using var response = await client.GetAsync("/orders", HttpCompletionOption.ResponseHeadersRead);
        using var text =
            new BrotliStream(await response.Content.ReadAsStreamAsync(), CompressionMode.Decompress);
        var part = new byte[100];
        var length = await text.ReadAsync(part);
        firstPartRead.SetResult();

        Assert.Equal("Green tea"u8.ToArray(), part[..length]);
    }

    [Fact]
    public async Task LeavesEventsOfServerPlain()
    {
        using var app =
            new TestedApp(
                new ResponseCompression(),
                new Routes(new Get("/events", () => Results.Text("data: tea", "text/event-stream")))
            );
        await app.StartAsync();

        Assert.Equal(
            "plain: data: tea",
            (
                await new EncodingTellingAnswers("br", app)
                    .Answer("/events")
            ).Body
        );
    }

    [Theory]
    [InlineData("Development", "https", "br")]
    [InlineData("Production", "https", "plain")]
    [InlineData("Production", "http", "br")]
    public async Task TakesFeatureForOneEnvironment(string environment, string scheme, string encoding)
    {
        using var app =
            new TestedApp(
                () => WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment }),
                new ResponseCompression(
                    new HttpsCompression()
                        .InDevelopment()
                ),
                new Routes(new Get("/orders", () => "Green tea"))
            );
        await app.StartAsync();

        Assert.Equal(
            $"{encoding}: Green tea",
            (
                await new EncodingTellingAnswers("br", app)
                    .Answer($"{scheme}://shop.example/orders")
            ).Body
        );
    }

    [Fact]
    public async Task IsNothingAnAppHasByItself()
    {
        using var app =
            new TestedApp(
                new Routes(new Get("/orders", () => "Green tea"))
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Add("Accept-Encoding", "br");
        using var response = await client.GetAsync("/orders");

        Assert.Equal(
            ("Green tea", 0),
            (await response.Content.ReadAsStringAsync(), response.Headers.Vary.Count)
        );
    }

    [Fact]
    public void RefusesSecondOne() =>
        Assert.StartsWith(
            "An app can have one ingredient for the compression",
            Assert.Throws<InvalidOperationException>(() =>
                new TestedApp(
                    new ResponseCompression(),
                    new ResponseCompression()
                ).Services
            ).Message
        );
}
