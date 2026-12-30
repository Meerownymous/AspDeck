# A browser checks each file before it uses it

## Decision

`StaticFiles` and `FallbackPage` send `Cache-Control: no-cache`. A browser keeps a file, but each time it uses the file,
it asks whether it is still the same. If the file hasn't changed, the browser gets a short 304.

You can name the paths whose files a browser keeps without asking:

```csharp
new StaticFiles()
    .Cached("/assets", TimeSpan.FromDays(365))
```

## Why

New pages should show up right after a deployment. Without the header, a browser guesses how long it keeps a file. An
old `index.html` then asks for scripts that are gone, and the page stays empty.

## Consequences

- A page with 20 files sends 20 short questions at each visit. With `.Cached`, it doesn't.
- A cached file needs a new name for each change, such as `app.3f2a.js`. Vite and other tools name files this way.
- The page of `FallbackPage` keeps `no-cache`, even with `.Cached("/", …)`.
- If two paths fit a file, [the last one counts](0033-a-smart-fits-what-it-extends.md).
- A [feature](0012-a-feature-changes-an-ingredient.md) can change the other `StaticFileOptions` of ASP.NET.
- An app has only one `StaticFiles` and one `FallbackPage`, because the options of a second one would do nothing.

## Rejected

- A long time for every file with a number in its name: AspDeck would have to guess which names change.
- Compressed files in memory: a server would keep each file twice.
