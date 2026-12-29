# A rule says which requests pass

## Decision

With a login by cookie or Basic Auth, an app answers 403 to a change that a browser sends for another website. An
`AllowedRequests` adds requests that pass:

```csharp
new AllowedRequests(request => request.Request.Headers.Origin == "https://partner.example")
```

The check lets each `GET`, `HEAD` and `OPTIONS` pass. For others, the first line that fits decides:

| Request | Answer |
| --- | --- |
| `Sec-Fetch-Site` is `same-origin` or `none` | passes |
| `Sec-Fetch-Site` has another value | 403 |
| neither `Sec-Fetch-Site` nor `Origin` | passes |
| `Origin` has the host and port of `Host` | passes |
| any other `Origin`, also `null` | 403 |

## Why

We do not want a page on a subdomain to order in the name of our user. Their browser sends our cookie along.
An app keeps this protection as it lets a partner in.

## Consequences

- Websites in [`AllowedOrigins`](0027-an-app-names-the-websites-that-may-call-it.md) pass, some
  [only without a login](0035-a-named-website-may-call-without-cookies.md).
- It covers open routes and `/logout` too. A route with `ShortCircuit` skips it.
- It acts behind the login, so the `POST` of a provider arrives.
- A proxy that changes the `Host` causes a 403 without `Sec-Fetch-Site`, unless the app
  [names it](0025-an-app-names-its-proxy.md).
- `Origin` counts without its scheme, for a proxy may remove HTTPS. An old browser then lets a page over HTTP pass.
- With any other login, or none, an `AllowedRequests` turns the check on.
- The [function](0036-an-interface-names-a-concept.md) sees only what the check would refuse. A stricter rule is a middleware.
- A `GET` that changes something and a WebSocket stay open to other websites.

## Rejected

- The antiforgery tokens of .NET 10: each form and script carries one.
- The check of .NET 11: it protects forms alone, and a route with JSON stays open.
- A check of requests with a cookie alone: another website could log a user in to a foreign account.
