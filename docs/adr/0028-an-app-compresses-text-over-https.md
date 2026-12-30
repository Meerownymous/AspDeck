# Over HTTPS, an app only compresses text if it asks for it

## Decision

`ResponseCompression` compresses text, JSON and SVG with Brotli or gzip if the browser asks for it. Over HTTPS it
compresses nothing, not even files, until the app asks. `Uncompressed` turns it off for single routes:

```csharp
new ResponseCompression()
    .AlsoOverHttps()

new Uncompressed(new Get("/search", (string word) => search.Page(word)))
```

The ingredient runs after `OnError`, so the answer to an exception isn't compressed.

## Why

A page should load faster.

An attacker could guess a secret from the length of a compressed answer (BREACH).

## Consequences

- Without `.AlsoOverHttps()`, it does nothing over HTTPS.
- BREACH needs an answer that contains a secret and repeats text of the request. Such a route needs `Uncompressed`.
- What counts is the protocol the browser uses, so an app [names its proxy](0025-an-app-names-its-proxy.md).
- Each answer that may be compressed has `Vary: Accept-Encoding`, for caches.
- The `ETag` stays that of the plain file, so a browser gets 304. You can't request parts of a compressed file, because
  they don't fit plain ones.
- Bytes that a route writes to the `Body` wait until it flushes them or ends.
- A file is compressed for each request.
- `text/event-stream` is never compressed.
- If a proxy already compresses, the app doesn't need `ResponseCompression`.

## Measured

A script of 83 KB, on an Apple laptop:

| Level | Brotli | gzip |
| --- | --- | --- |
| `Fastest` | 37 KB in 0.24 ms | 37 KB in 0.12 ms |
| `Optimal` | 27 KB in 0.37 ms | 26 KB in 0.43 ms |

We take `Optimal`. It saves 10 KB, and those would take 8 ms over 10 Mbit/s.

## Rejected

- Compression over HTTPS from the start: an app would be open to BREACH unnoticed.
- Only files over HTTPS, as in ASP.NET: two rules to remember.
- A place around `OnError`: if a route fails halfway, the rest of its answer spoils the one of `OnError`.
- A weak `ETag`: ASP.NET then sends an unchanged file again.
