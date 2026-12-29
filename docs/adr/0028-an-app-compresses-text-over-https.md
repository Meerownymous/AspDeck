# An app compresses text over HTTPS once it asks for it

## Decision

`ResponseCompression` compresses text, JSON and SVG with Brotli or gzip for a browser that asks for it. Over HTTPS
every answer stays plain, files too, until the app asks. `Uncompressed` keeps single routes plain:

```csharp
new ResponseCompression()
    .AlsoOverHttps()

new Uncompressed(new Get("/search", (string word) => search.Page(word)))
```

The ingredient acts behind `OnError`, so the answer to an exception goes out plain.

## Why

We want a page to load faster.

We do not want the length of an answer to tell an attacker a secret (BREACH).

## Consequences

- Alone it does nothing over HTTPS.
- BREACH needs an answer that holds a secret and repeats text of the request. Such a route needs `Uncompressed`.
- What the browser uses counts, so an app [names its proxy](0025-an-app-names-its-proxy.md).
- Each answer that may be compressed has `Vary: Accept-Encoding`, for caches.
- The `ETag` stays that of the plain file, so a browser gets 304. A compressed file
  offers no parts, for they do not fit plain ones.
- Bytes that a route writes to the `Body` wait until it flushes them or ends.
- A file is compressed at each request.
- `text/event-stream` stays plain.
- An app behind a proxy that compresses needs no `ResponseCompression`.

## Measured

A script of 83 KB, on an Apple laptop:

| Level | Brotli | gzip |
| --- | --- | --- |
| `Fastest` | 37 KB in 0.24 ms | 37 KB in 0.12 ms |
| `Optimal` | 27 KB in 0.37 ms | 26 KB in 0.43 ms |

We take `Optimal`: 10 KB take 8 ms over 10 Mbit/s.

## Rejected

- Compression over HTTPS from the start: an app would be open to BREACH unnoticed.
- Files alone over HTTPS, as ASP.NET has it: two rules to remember.
- A place around `OnError`: if a route fails halfway, the rest of its answer spoils the one of `OnError`.
- A weak `ETag`: ASP.NET then sends an unchanged file again.
