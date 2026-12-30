# Files are served before the login

## Decision

`StaticFiles` serves the folder `wwwroot` at the place `Files`, before the app chooses a route and checks the login. It
takes the first folder that exists:

1. the web root of ASP.NET, which is `wwwroot` in the folder where the app starts
2. `wwwroot` next to the program
3. `wwwroot` of the project, which the Web SDK writes to `*.staticwebassets.runtime.json` next to the program

## Why

The login page has to load for a person who isn't logged in yet. Otherwise a route such as `/{*page}` in a `Closed`
would return 401 for the script of that page.

An app should find its files even if an editor starts it in the build output, which has no `wwwroot`.

## Consequences

- Everyone can read the folder, even if a fallback policy asks for a login on every route.
- A file wins over a route such as `/{*page}`, but they [can't share a fixed
  path](0038-a-file-leaves-a-fixed-path-to-its-route.md).
- Middleware at `BeforeFiles` can change the path, but doesn't see a route yet.
- If a name begins with a dot, the routes answer, except for `.well-known`. ASP.NET itself serves `.git/config.txt`.
- In development, ASP.NET puts the project folder first.
- Without the folder, the app doesn't start, by [ADR 0002](0002-an-app-put-together-wrong-does-not-start.md).

## Rejected

- `MapStaticAssets` of ASP.NET: its files are routes, so a login or a fallback policy closes them.
- Only a warning for a missing folder: every page returns 404.
- Files behind a login: one forgotten line would lock the login page.
