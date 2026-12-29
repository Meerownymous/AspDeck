# A browser asks for each file

## Decision

`StaticFiles` and `FallbackPage` send `Cache-Control: no-cache`. A browser keeps a file and asks at each use whether it is
still the same. An unchanged file gets a short 304.

An app names the paths whose files a browser keeps without asking:

```csharp
new StaticFiles()
    .Cached("/assets", TimeSpan.FromDays(365))
```

## Why

We want new pages to show right after a deployment. Without the header a browser guesses how long it keeps a file. An
old `index.html` then asks for scripts that are gone, and the page stays empty.

## Consequences

- A page with 20 files asks 20 short questions at each visit. `.Cached` spares them.
- A cached file needs a new name for each change, such as `app.3f2a.js`. Vite and other tools name files this way.
- The page of `FallbackPage` keeps `no-cache`, also beside `.Cached("/", …)`.
- If two paths fit a file, [the last one counts](0033-a-smart-fits-what-it-extends.md).
- A [feature](0012-a-feature-changes-an-ingredient.md) changes the other `StaticFileOptions` of ASP.NET.
- An app has one `StaticFiles` and one `FallbackPage`, for the options of a second one would do nothing.

## Rejected

- A long time for every file with a number in its name: AspDeck would guess which names change.
- Compressed files in memory: a server would hold each file a second time.
