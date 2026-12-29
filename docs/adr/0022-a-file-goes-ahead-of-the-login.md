# A file goes ahead of the login

## Decision

`StaticFiles` serves the folder `wwwroot` at the place `Files`, ahead of the choice of a route and of the
login. The first folder that exists counts:

1. the web root of ASP.NET, which is `wwwroot` where the app starts
2. `wwwroot` beside the program
3. `wwwroot` of the project, which the Web SDK notes in `*.staticwebassets.runtime.json` beside the program

## Why

We want the login page to load for a person who is not logged in yet. A route such as `/{*page}` in a `Closed` would
otherwise answer 401 to the script of that page.

We want an app to find its files if an editor starts it in the build output, which has no `wwwroot`.

## Consequences

- Everyone can read the folder, also if a fallback policy asks each route for a login.
- A file wins over a route such as `/{*page}`, and
  [shares no fixed path](0038-a-file-leaves-a-fixed-path-to-its-route.md) with one.
- Middleware at `BeforeFiles` may change the path, and sees no route yet.
- A name that begins with a dot is left to the routes, except for `.well-known`. ASP.NET by itself serves
  `.git/config.txt`.
- In development ASP.NET puts the folder of the project first.
- Without the folder an app does not start, by [ADR 0002](0002-an-app-put-together-wrong-does-not-start.md).

## Rejected

- `MapStaticAssets` of ASP.NET: its files are routes, so a login and a fallback policy close them.
- A warning for a missing folder: each page gets 404.
- Files behind a login: a forgotten line would lock the login page.
