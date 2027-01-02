# Each caller has a request limit

## Decision

`RequestLimit` limits how many requests each caller may send in a span of time. `Limited` does the same for its
routes together:

```csharp
new RequestLimit(100, TimeSpan.FromMinutes(1))
new Limited(10, TimeSpan.FromMinutes(1), new Post("/login", …), new Post("/orders", …))
new Get("/report", …).Limited(10, TimeSpan.FromMinutes(1))
```

A request over a limit gets 429 and `Retry-After`. A span begins with the first request. The caller is the user, or the
IP address on a route without a login. With IPv6, each network of 64 bits is one address.

Both count before `Login`, and ask the login of the route who sends the request.

## Why

One caller could slow the app down for everyone, or guess passwords forever.

## Consequences

- An address that has used up a limit gets 429 before the login. Its users wait too.
- `.UsersBypassAddressLimit()` lets them pass a `RequestLimit`. The address can then fail as many logins again.
- A burst from one address waits for its running logins.
- A request counts for every limit, even if one refuses it.
- Around the end of a span, a caller can send twice the number.
- Files, redirects, preflights, a `ShortCircuit()` and an `Unlimited` don't count. Unknown paths do.
- Each server [counts by itself](0008-an-app-brings-what-its-servers-share.md).
- At 100,000 callers, 60 MB at most, a limit starts from zero.
- If an app doesn't name its [proxy](0025-an-app-names-its-proxy.md), all visitors count as one.

## Rejected

- The rate limiter of ASP.NET: its `Retry-After` gives the whole span.
- A count after the login: a burst of guesses would be free.
- Users who always get past a used-up address: a correct password would stand out.
