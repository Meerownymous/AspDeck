# A request over HTTP is redirected to HTTPS

## Decision

`Https` redirects each request over HTTP with status 307. It runs at the place `Https`, before everything except the
error handling, the [proxy](0025-an-app-names-its-proxy.md) and [`/health`](0026-a-hoster-asks-at-health.md). It takes
the first port that exists:

1. the setting `HTTPS_PORT`
2. the lowest one among the HTTPS addresses of the app
3. 443, with [a warning](0039-a-start-tells-what-looks-wrong.md) unless the app has an ingredient for its proxy

An answer over HTTPS has the header `Strict-Transport-Security` with 30 days. Exceptions are `localhost`, `127.0.0.1`,
`[::1]` and the answer to an exception, whose headers ASP.NET clears.

## Why

Without the redirect, a login cookie could travel unencrypted.

An app also has to work if only its proxy has an HTTPS address.

## Consequences

- Middleware at `BeforeFiles` never sees a request over HTTP.
- A `POST` keeps its method and body, but the first try was unencrypted.
- For a browser, a page over HTTP is another website. Its `POST` gets 403 from the [rule for a login by cookie or Basic
  Auth](0021-a-rule-says-which-requests-pass.md).
- If a proxy removes HTTPS, the app redirects forever until it [names it](0025-an-app-names-its-proxy.md).
- `.For(…)` sets another time. With zero, browsers can go back to HTTP. With any other time under a second, the app
  doesn't start.
- `.WithSubdomains()` locks out subdomains without HTTPS.

## Rejected

- `UseHttpsRedirection` of ASP.NET: without a port, it only warns and answers over HTTP.
- No start without an HTTPS address: an app behind a proxy has none.
- Status 308: browsers remember it.
- 365 days: a mistake would last a year.
