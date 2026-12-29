# An unknown path gets the page

## Decision

`FallbackPage` answers a `GET` or `HEAD` of a path without a route with `index.html`, and with status 200. The first line
that fits decides:

| Request | Answer |
| --- | --- |
| `StaticFiles` serve a file at the path | the file |
| a route has the path, also a closed one or one for another method | that of the route, also 401, 403 or 405 |
| another method | 404 |
| a dot follows the last slash, or begins any part of the path | 404 |
| any other path | the page |

## Why

We want a link such as `/orders/7` to work if a person opens it or reloads the page. The frontend draws it.

We do not want a browser to read the page as a script if `/app.js` is missing.

## Consequences

- The page passes the login as a route for everyone, so `/login/callback` stays with its login.
- Middleware sees a request for the page at each place. At `BeforeLogin` it may see no route yet.
- A fallback policy of ASP.NET opens the page. Without a login it answers 401 in place of each 404 and 405.
- A wrong path of an API gets the page too. A route such as `/api/{*path}` answers it with 404.
- `/users/a.b` gets 404, and `/users/a.b/orders` the page.
- An app without `StaticFiles` or `index.html` does not start, by
  [ADR 0002](0002-an-app-put-together-wrong-does-not-start.md).

## Rejected

- `MapFallbackToFile` of ASP.NET: the page would hide the 405 of a route for another method.
- The page only for a request that accepts HTML: a link would fail in programs that ask for anything.
- The page built into `StaticFiles`: an app with files alone would lose its 404.
