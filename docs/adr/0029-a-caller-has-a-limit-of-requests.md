# A caller has a limit of requests

## Decision

`RequestLimit` allows each caller a number of requests in a span of time:

```csharp
new RequestLimit(100, TimeSpan.FromMinutes(1))
```

A request beyond it gets 429, and `Retry-After` says when the span is over. A span begins with the first request.
The caller is the user, or the IP address on a route without a login. IPv6 counts by network of 64 bits.

It acts at the place `RequestLimit`, ahead of `Login`, and asks the login of the route who sends the request.

## Why

We do not want one caller to slow the app down for everyone, or to guess passwords without end.

## Consequences

- An address that used up its limit gets 429 ahead of the login. Users at that address wait too.
- Checks already running still finish.
- Around the end of a span, a caller may send twice the number.
- Files, `/health`, redirects and preflights are free. Unknown paths and login paths count, and a `ShortCircuit()` does not.
- Each server [counts by itself](0008-an-app-brings-what-its-servers-share.md), and a restart begins anew.
- With 100,000 callers in one span, all limits begin anew. They take 40 MB at most.
- Without its [proxy](0025-an-app-names-its-proxy.md), an app takes all visitors for one.

## Rejected

- The rate limiter of ASP.NET: its `Retry-After` names the whole span, also one second before the end.
- A count behind the login: wrong passwords would be free.
- Users who get past a used-up address: a right password would show among wrong ones.
- A sliding window: it keeps more for each caller.
