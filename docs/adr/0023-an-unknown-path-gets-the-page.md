# An unknown path gets the page

## Decision

If a path has no route, `FallbackPage` answers a `GET` or `HEAD` with `index.html` and status 200. The first line that
fits decides:

| Request | Answer |
| --- | --- |
| `StaticFiles` has a file at the path | the file |
| a route has the path, even if it is closed or for another method | the answer of the route, which may be 401, 403 or 405 |
| the path is below the path of an `.Except(…)`, with any method | 404, or the result the app names |
| the method is not `GET` or `HEAD` | 404 |
| there is a dot after the last slash, or at the start of any part of the path | 404 |
| any other path | the page |

## Why

A link such as `/orders/7` has to work when a person opens it or reloads the page. The frontend draws it.

If `/app.js` is missing, a browser would otherwise read the page as a script.

## Consequences

- For the login, the page is a route for everyone, so `/login/callback` still goes to its login.
- Middleware at every place sees a request for the page. At `BeforeLogin` it may not see a route yet.
- A fallback policy of ASP.NET leaves the page open. Without a login, it returns 401 instead of each 404 and 405.
- A wrong path of an API gets the page too, unless the app has `.Except("/api")`.
- One result object answers all requests below its path. Each one gets its own copy of problem details, but a stream
  only works for the first one.
- `/users/a.b` gets 404, and `/users/a.b/orders` gets the page.
- Without `StaticFiles` or `index.html`, the app doesn't start, by [ADR
  0002](0002-an-app-put-together-wrong-does-not-start.md).

## Rejected

- A function for that result: a route `/api/{*path}` already takes one.
- `MapFallbackToFile` of ASP.NET: the page would hide the 405 of a route for another method.
- The page only for requests that accept HTML: a link would fail in programs that accept anything.
- The page as part of `StaticFiles`: an app that only has files would lose its 404.
