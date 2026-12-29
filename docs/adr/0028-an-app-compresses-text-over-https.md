# An app compresses text over HTTPS

## Decision

`ResponseCompression` compresses text, JSON and SVG with Brotli or gzip for a browser that asks for it, also over HTTPS.
`Uncompressed` stands around routes whose answers stay plain:

```csharp
new Uncompressed(new Get("/search", (string word) => search.Page(word)))
```

The ingredient acts at two places. `ErrorCompression`, around `OnError`, compresses the answer to an exception. `Compression`, behind
it, compresses every other one.

## Why

We want a page to load faster over a slow connection, and nearly every app runs on HTTPS.

## Consequences

- An answer that holds a secret and repeats text of a request gives the secret away (BREACH). The README names this risk.
- The answer to an exception on an `Uncompressed` route is plain too.
- Each answer that may be compressed has `Vary: Accept-Encoding`, for caches.
- The `ETag` stays that of the plain file, so a browser gets 304. A program that joins compressed parts with
  plain ones breaks the file, and a compressed file therefore offers no parts.
- A small answer may grow by a few bytes.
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

- Plain answers over HTTPS, as ASP.NET has it: the ingredient would do nothing in most apps, unnoticed.
- One place around `OnError`: if a route fails halfway, the rest of its answer spoils the one of `OnError`.
- A weak `ETag`: ASP.NET then sends an unchanged file again.
