# An app names the websites that may call it

## Decision

`AllowedOrigins` names each website whose pages may call the app from a browser:

```csharp
new AllowedOrigins("https://www.shop.example", "https://staff.shop.example")
```

A name is an origin: scheme, host and port. A path, a `*` or a missing scheme keeps the app from starting.

It stands behind `Https` and ahead of files, routes and the login. A page of a named website may use every method and
header, and may send the login cookie. The [built-in rule](0021-a-rule-says-which-requests-pass.md) lets it pass.
[`WithoutCookies`](0035-a-named-website-may-call-without-cookies.md) keeps the cookie back.
Developers know this as CORS.

## Why

We want to host a frontend apart from its API, and it needs to read a 401 too.

## Consequences

- A script on a named website can do all a logged-in user may.
- An `AllowedRequests` has the last word. It lets named websites pass with an `OriginAllowingRule`.
- A page of any other website reads no answer. Without a login by cookie or Basic Auth, its
  simple `POST` still acts.
- The cookie of an `OpenIdLogin` is `SameSite=Lax`, so browsers send it within one domain alone.
- A browser blocks a call that `Https` redirects, and one to `/health`.
- Every other answer has `Vary: Origin`, for caches.
- A feature changes the `CorsPolicy`, such as the headers a page can read.
- A route with `[EnableCors]` or `[DisableCors]` answers 500.

## Rejected

- `*`: every website could act for our user.
- `https://*.shop.example`: it lets a forgotten subdomain in.
- No cookie by default: Basic Auth alone would work.
- Names that pass each `AllowedRequests`: any program can write an `Origin`.
