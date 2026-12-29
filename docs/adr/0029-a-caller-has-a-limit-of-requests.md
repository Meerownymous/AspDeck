# A caller has a limit of requests

## Decision

`RequestLimit` allows each caller a number of requests in a span of time, and `Limited` does so for its
routes together:

```csharp
new RequestLimit(100, TimeSpan.FromMinutes(1))
new Limited(10, TimeSpan.FromMinutes(1), new Post("/login", …), new Post("/orders", …))
new Get("/report", …).Limited(10, TimeSpan.FromMinutes(1))
```

A request beyond a limit gets 429 and `Retry-After`. A span begins with the first request. The caller is the user, or
the IP address on a route without a login. IPv6 counts by network of 64 bits.

Both count ahead of `Login`, and ask the login of the route who sends the request.

## Why

We do not want one caller to slow the app down for everyone, or to guess passwords without end.

## Consequences

- An address that used up a limit gets 429 ahead of the login. Its users wait too.
- `.UsersBypassAddressLimit()` lets them pass a `RequestLimit`. The address then has as many failing login checks as requests.
- A request counts for every limit, also if one refuses it.
- Around the end of a span, a caller may send twice the number.
- Files, a `Health`, redirects and preflights are free. Unknown paths count, and a `ShortCircuit()` does not.
- Each server [counts by itself](0008-an-app-brings-what-its-servers-share.md).
- With 100,000 callers in one span, a limit begins anew. It takes 40 MB at most.
- Without its [proxy](0025-an-app-names-its-proxy.md), an app takes all visitors for one.

## Rejected

- The rate limiter of ASP.NET: its `Retry-After` names the whole span.
- A count behind the login: wrong passwords would be free.
- Users who always get past a used-up address: a right password would show among wrong ones.
