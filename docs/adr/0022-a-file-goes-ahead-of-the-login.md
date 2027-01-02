# Files are served before the login

## Decision

`StaticFiles` serves the folder `wwwroot` at the place `Files`, ahead of the routes and the login. It takes the first
folder that exists:

1. the web root of ASP.NET, which is `wwwroot` in the folder where the app starts
2. `wwwroot` next to the program
3. `wwwroot` of the project

An app doesn't start if a file answers the fixed path of a `GET` route.

## Why

The login page has to load for a person who isn't logged in yet. Otherwise a route such as `/{*page}` in a `Closed`
would return 401 for the script of that page.

If a file hid the route `/teas`, it would never run again.

An editor may start the app in the build output, which has no `wwwroot`.

## Consequences

- Everyone can read the folder, even if a fallback policy asks for a login on every route.
- A file wins over a route with a parameter, and so does a file that is added after the start.
- If a name begins with a dot, the routes answer, except for `.well-known`. ASP.NET itself serves `.git/config.txt`.
- Without the folder, the app [doesn't start](0002-an-app-put-together-wrong-does-not-start.md).

## Rejected

- `MapStaticAssets` of ASP.NET: its files are routes, so a login or a fallback policy closes them.
- Only a warning in these cases: nobody reads it in time.
- Files behind a login: one forgotten line would lock the login page.
- A check of routes with a parameter: `/{*page}` matches every file, and it is meant to.
