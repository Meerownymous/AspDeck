# Large files

This page shows how users upload and download large files, and how your server needs only a little memory for it. For
the files of your page, such as scripts and pictures, there is [`StaticFiles`](frontend.md#serve-files).

## Take an upload as a stream

> **Ada:** As a user, I want to upload the video of our tea tasting.\
> **Dev:** As a developer, I want the server to stay up, even if a hundred people upload at once.

A route function can take a `Stream`. It gets the file piece by piece, while the browser is still sending it:

```csharp
new Routes(
    new Closed(
        login,
        // Takes up to 500 MB, stores the video and returns its id.
        new Post("/videos",
            [RequestSizeLimit(500_000_000)]
            (Stream video, CancellationToken cancel) =>
                videos.Save(video, cancel)
        )
    )
)
```

ASP.NET refuses a body above 30,000,000 bytes with a 413. `[RequestSizeLimit]` from `Microsoft.AspNetCore.Mvc` changes this
limit for one route, and all others keep it. Uploads can fill your disk, so we put the route into a `Closed`.

`videos` is our own object. This one keeps each video in a file:

```csharp
public interface IVideos
{
    Task<Guid> Save(Stream video, CancellationToken cancel = default);
    bool Has(Guid id);
    string Path(Guid id);
}

public sealed class FileVideos(string folder) : IVideos
{
    public async Task<Guid> Save(
        Stream video,
        CancellationToken cancel = default
    )
    {
        var id = Guid.NewGuid();
        var unfinished = $"{Path(id)}.unfinished";
        try
        {
            await using (var file = File.Create(unfinished))
                await video.CopyToAsync(file, cancel);
            File.Move(unfinished, Path(id));
        }
        finally
        {
            File.Delete(unfinished);
        }
        return id;
    }

    public bool Has(Guid id) => File.Exists(Path(id));

    public string Path(Guid id) =>
        System.IO.Path.Combine(folder, $"{id}.mp4");
}
```

If the connection breaks, `CopyToAsync` throws. The unfinished file then disappears, and nobody can download half a video.

In the browser, you send the file as it is:

```js
// input is an <input type="file">.
const response = await fetch("/videos", {
    method: "POST",
    body: input.files[0]
});
const id = await response.json();
```

## A smaller limit

> **Ada:** As a user, I want the shop to stay fast, whatever other people send to it.\
> **Dev:** As a developer, I want a route to refuse a body that is much larger than any real order.

The app keeps a JSON body in memory while it reads it. With `.SizeLimited(…)`, a route takes only as many bytes as an order
needs:

```csharp
new Post("/orders")
    // At most 10 KB.
    .Taking(new JsonBody<NewOrder>().SizeLimited(10_000))
    .Responding(orders.Add, new Created201(), new Conflict409())
```

| Question | Answer |
| --- | --- |
| What does a client get for a larger body? | a 413, and your method doesn't run |
| What about my own value that reads the body? | put it into a `SizeLimitedBody`: `new SizeLimitedBody<Csv>(10_000, new CsvBody())` |
| What if a route has several limits? | the smallest one counts |
| What if the body arrives in chunks? | the server also counts the few bytes between them |
| How do I test the 413? | start a `WebApp` and send the request to its `Url`, because a `TestedApp` has no limit |

`SizeLimited` and `SizeLimitedBody` are in the namespace `AspDeck.Http`.

## Send a file as a stream

> **Ada:** As a user, I want to jump to the middle of a video without waiting for the first half.\
> **Dev:** As a developer, I want ASP.NET to send just the part that the browser asks for.

```csharp
new Get("/videos/{id}",
    Results<PhysicalFileHttpResult, NotFound> (Guid id) =>
        videos.Has(id)
            ? TypedResults.PhysicalFile(
                videos.Path(id),
                "video/mp4",
                enableRangeProcessing: true
            )
            : TypedResults.NotFound()
)
```

With `enableRangeProcessing`, a browser can ask for a part of the file:

| What the browser sends | What it gets |
| --- | --- |
| `Range: bytes=1000-1999` | 206 with these 1,000 bytes |
| no `Range` | 200 with the whole file |

If your file is in another storage, use `TypedResults.Stream(stream, "video/mp4", enableRangeProcessing: true)`. It only
sends parts if the stream can seek, which means it can jump to a position.

## What loads a whole file into memory

| What you write | What happens | What you write for large files |
| --- | --- | --- |
| `byte[]` in a record of the body | The file is in the JSON as Base64, a third larger, and the app reads all of it first. | a `Stream` as a parameter |
| `File.ReadAllBytes` or `TypedResults.Bytes` | The whole file is in memory for each download. | `TypedResults.PhysicalFile` |
| a `MemoryStream` | It keeps everything you copy into it. | `File.Create`, or the stream of your storage |

A hundred uploads of 500 MB would need 50 GB this way.

## Limits outside of your app

A server in front of your app can have its own limit. It refuses a large upload before your route sees it:

| Server | Limit | Where you change it |
| --- | --- | --- |
| nginx | 1 MB | `client_max_body_size` |
| IIS | 30,000,000 bytes | `maxAllowedContentLength` in the `web.config` |
