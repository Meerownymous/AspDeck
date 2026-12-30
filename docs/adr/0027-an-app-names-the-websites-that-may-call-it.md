# An app names the websites that may call it

## Decision

`AllowedOrigins` names each website whose pages may call the app from a browser:

```csharp
new AllowedOrigins("https://www.shop.example", "https://staff.shop.example")
```

A name is an origin: scheme, host and port. If it has a path or a `*`, or no scheme, the app doesn't start.

It runs after `Https` and before files, routes and the login. A page of a named website may use every method and header,
and may send the login cookie. The [built-in check](0021-a-rule-says-which-requests-pass.md) lets it pass. With
[`WithoutCookies`](0035-a-named-website-may-call-without-cookies.md), it can't use the cookie. Developers know this as
CORS.

## Why

We want to host a frontend separately from its API, and the frontend has to be able to read a 401 too.

## Consequences

- A script on a named website can do everything a logged-in user may do.
- The named websites also pass if the app has an `AllowedRequests`.
- A page of any other website can't read an answer. Without a login by cookie or Basic Auth, its simple `POST` still
  takes effect.
- The cookie of an `OpenIdLogin` is `SameSite=Lax`, so browsers only send it within one domain.
- A browser blocks a call that `Https` redirects, and a call to `/health`.
- Every other answer has `Vary: Origin`, for caches.
- A feature can change the `CorsPolicy`, such as the headers a page can read.
- A route with `[EnableCors]` or `[DisableCors]` returns 500.

## Rejected

- `*`: every website could act for our user.
- `https://*.shop.example`: it would let in a subdomain that everyone forgot.
- No cookie by default: only Basic Auth would work.
