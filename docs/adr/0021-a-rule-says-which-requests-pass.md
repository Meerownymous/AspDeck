# A rule says which requests pass

## Decision

An app with a login by cookie or Basic Auth returns 403 if a browser sends a change from another website. An
`AllowedRequests` lets more requests pass:

```csharp
new AllowedRequests(request => request.Request.Headers.Origin == "https://partner.example")
```

The check lets every `GET`, `HEAD` and `OPTIONS` pass. For all others, the first line that fits decides:

| Request | Answer |
| --- | --- |
| `Sec-Fetch-Site` is `same-origin` or `none` | passes |
| `Sec-Fetch-Site` has another value | 403 |
| there is no `Sec-Fetch-Site` and no `Origin` | passes |
| `Origin` has the same host and port as `Host` | passes |
| any other `Origin`, including `null` | 403 |

## Why

A page on a subdomain could place an order in the name of our user, because the browser sends our cookie along. If an
app lets a partner in, it keeps this protection.

## Consequences

- Websites in [`AllowedOrigins`](0027-an-app-names-the-websites-that-may-call-it.md) pass, some [only without a
  login](0035-a-named-website-may-call-without-cookies.md).
- It covers open routes and `/logout`, but skips a route with `ShortCircuit`.
- It runs after the login, so a provider's `POST` gets through.
- If a proxy changes the `Host`, requests without `Sec-Fetch-Site` can get 403, unless the app [names
  it](0025-an-app-names-its-proxy.md).
- It ignores the scheme of `Origin`, because a proxy may remove HTTPS. With an old browser, a page over HTTP then
  passes.
- With any other login, or none, an `AllowedRequests` turns the check on.
- The [function](0036-an-interface-names-a-concept.md) only sees what the check would refuse. For a stricter rule, write
  a middleware.
- Other websites can still call a `GET` that changes something, and open a WebSocket.

## Rejected

- The antiforgery tokens of .NET 10: each form and script sends one.
- The check of .NET 11: it only protects forms, so a route with JSON stays open.
- A check only for requests with a cookie: another website could log a user in to someone else's account.
