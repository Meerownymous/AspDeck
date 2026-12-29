# A rule says which requests pass

## Decision

An `IRequestRule` says which requests an app answers. Every other one gets 403. With a login by cookie or Basic Auth, it
is the `SameOriginRule`. An `AllowedRequests` of the app replaces it:

```csharp
new AllowedRequests(new PartnerAllowingRule(new SameOriginRule()))
```

The `SameOriginRule` lets each `GET`, `HEAD` and `OPTIONS` pass. For any other request, the first line that fits decides:

| Request | Answer |
| --- | --- |
| `Sec-Fetch-Site` is `same-origin` or `none` | passes |
| `Sec-Fetch-Site` has another value | 403 |
| neither `Sec-Fetch-Site` nor `Origin` | passes |
| `Origin` has the host and port of `Host` | passes |
| any other `Origin`, also `null` | 403 |

## Why

We do not want a page on a subdomain to order in the name of our user. Their browser sends our cookie along from there.

## Consequences

- Websites in [`AllowedOrigins`](0027-an-app-names-the-websites-that-may-call-it.md) pass it, some
  [without a login alone](0035-a-named-website-may-call-without-cookies.md).
- The rule covers open routes and `/logout` too. A route with the `ShortCircuit` of ASP.NET skips it.
- It acts behind the login, so the `POST` of a provider arrives. Middleware ahead of the login sees each request.
- A proxy that changes the `Host` causes a 403 without `Sec-Fetch-Site`, as over plain HTTP, unless the app
  [names it](0025-an-app-names-its-proxy.md).
- `Origin` counts without its scheme, for a proxy may take HTTPS off. An old browser then lets a page over HTTP pass.
- AspDeck sees a login by `AddCookie` or Basic Auth. Any other needs an `AllowedRequests`.
- A `GET` that changes something and a WebSocket stay open to other websites.

## Rejected

- The antiforgery tokens of .NET 10: each form and script carries one.
- The check of .NET 11: it protects forms alone, and a route with JSON stays open.
- A check of requests with a cookie alone: another website could log a user in to a foreign account.
