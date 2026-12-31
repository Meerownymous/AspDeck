using System.IO.Pipelines;
using System.Net;
using System.Net.Http.Json;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Tonga.IO;
using Xunit;
using Url = AspDeck.Ingredient.Url;

namespace AspDeck.Tests.Route;

public sealed class LargeFileTests
{
    [Theory]
    [InlineData("/large", 30_000_001, HttpStatusCode.OK)]
    [InlineData("/large", 40_000_001, HttpStatusCode.RequestEntityTooLarge)]
    [InlineData("/usual", 30_000_000, HttpStatusCode.OK)]
    [InlineData("/usual", 30_000_001, HttpStatusCode.RequestEntityTooLarge)]
    public async Task TakesLargerBodyInMarkedRoute(string path, int bytes, HttpStatusCode status)
    {
        var url = new UnusedUrl().Str();
        using var app =
            new WebApp(
                new Url(url),
                new Routes(
                    new Post(
                        "/large",
                        [RequestSizeLimit(40_000_000)] (Stream body) => body.CopyToAsync(Stream.Null)
                    ),
                    new Post("/usual", (Stream body) => body.CopyToAsync(Stream.Null))
                )
            );
        await app.StartAsync();
        using var client = new HttpClient();
        using var request =
            new HttpRequestMessage(HttpMethod.Post, $"{url}{path}")
            {
                Content = new ByteArrayContent(new byte[bytes])
            };
        request.Headers.ExpectContinue = true;
        using var response = await client.SendAsync(request);

        Assert.Equal(status, response.StatusCode);
    }

    [Fact]
    public async Task ReadsUploadWhileItArrives()
    {
        var upload = new Pipe();
        var firstByte = new TaskCompletionSource<int>();
        using var app =
            new TestedApp(
                new Routes(
                    new Post(
                        "/videos",
                        async (Stream video) =>
                        {
                            firstByte.TrySetResult(await video.ReadAsync(new byte[1]));
                            await video.CopyToAsync(Stream.Null);
                        }
                    )
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        await upload.Writer.WriteAsync(new byte[10]);
        var response =
            client.PostAsync(
                "/videos",
                new StreamContent(upload.Reader.AsStream())
            );
        var readBytes =
            await firstByte.Task.WaitAsync(
                TimeSpan.FromSeconds(10)
            );
        await upload.Writer.CompleteAsync();
        await response;

        Assert.Equal(1, readBytes);
    }

    [Theory]
    [InlineData("bytes=2-4", HttpStatusCode.PartialContent, "234")]
    [InlineData("bytes=7-", HttpStatusCode.PartialContent, "789")]
    [InlineData("", HttpStatusCode.OK, "0123456789")]
    public async Task SendsPartOfUploadedFile(string range, HttpStatusCode status, string content)
    {
        using var folder = new TempDirectory();
        var videos = new FileVideos(folder.Value().FullName);
        using var app =
            new TestedApp(
                new Routes(
                    new Post(
                        "/videos",
                        (Stream video, CancellationToken cancel) => videos.Save(video, cancel)
                    ),
                    new Get(
                        "/videos/{id}",
                        Results<PhysicalFileHttpResult, NotFound> (Guid id) =>
                            videos.Has(id)
                                ? TypedResults.PhysicalFile(
                                    videos.Path(id),
                                    "video/mp4",
                                    enableRangeProcessing: true
                                )
                                : TypedResults.NotFound()
                    )
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var upload = await client.PostAsync("/videos", new StringContent("0123456789"));
        using var request =
            new HttpRequestMessage(
                HttpMethod.Get,
                $"/videos/{await upload.Content.ReadFromJsonAsync<Guid>()}"
            );
        request.Headers.TryAddWithoutValidation("Range", range);
        using var response = await client.SendAsync(request);

        Assert.Equal(
            (status, content),
            (response.StatusCode, await response.Content.ReadAsStringAsync())
        );
    }

    [Fact]
    public async Task KeepsNoFileOfBrokenUpload()
    {
        using var folder = new TempDirectory();
        var upload = new Pipe();
        await upload.Writer.WriteAsync(new byte[10]);
        await upload.Writer.CompleteAsync(new IOException("The connection broke."));
        await Record.ExceptionAsync(() =>
            new FileVideos(folder.Value().FullName)
                .Save(upload.Reader.AsStream())
        );

        Assert.Empty(
            folder
                .Value()
                .EnumerateFiles()
        );
    }
}
