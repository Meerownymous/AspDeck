# A request over HTTP goes to HTTPS

## Decision

`Https` redirects each request over HTTP with status 307. It acts at the place `Https`, ahead of all but the
error handling, the [proxy](0025-an-app-names-its-proxy.md) and [`/health`](0026-a-hoster-asks-at-health.md).
The first port that exists counts:

1. the setting `HTTPS_PORT`
2. the lowest one among the HTTPS addresses of the app
3. 443, with [a warning](0039-a-start-tells-what-looks-wrong.md) unless the app has an ingredient for its proxy

An answer over HTTPS has the header `Strict-Transport-Security` with 30 days. Exceptions are `localhost`, `127.0.0.1`,
`[::1]` and the answer to an exception, whose headers ASP.NET clears.

## Why

We do not want a login cookie to travel unencrypted.

We want an app to work if its proxy alone has an HTTPS address.

## Consequences

- Middleware at `BeforeFiles` sees no request over HTTP.
- A `POST` keeps its method and body, yet its first try was unencrypted.
- A browser counts a page over HTTP as another website. Its `POST` gets 403 from the
  [rule for a login by cookie or Basic Auth](0021-a-rule-says-which-requests-pass.md).
- Behind a proxy that takes HTTPS off, the app redirects forever until it [names the proxy](0025-an-app-names-its-proxy.md).
- `.For(…)` sets another time. Zero lets browsers go back to HTTP. Under a second no app starts.
- `.WithSubdomains()` shuts out a subdomain without HTTPS.

## Rejected

- `UseHttpsRedirection` of ASP.NET: without a port it warns and answers over HTTP.
- No start without an HTTPS address: an app behind a proxy has none.
- Status 308: browsers keep it.
- 365 days: a mistake would last a year.
