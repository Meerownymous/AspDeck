# An app does not start if a file hides a route

## Decision

An app does not start if a file of `StaticFiles` answers the fixed path of a `GET` route. An `index.html` answers the
path of its folder. The message names both the file and the route:

```text
The file wwwroot/teas/index.html answers GET /teas ahead of the route GET /teas.
Name another path for the route, or rename the file.
```

## Why

[A file goes ahead of a route](0022-a-file-goes-ahead-of-the-login.md). If somebody adds a `teas/index.html`, the route
`new Get("/teas", …)` would never run again, and nobody would be told.

## Consequences

- The app looks for one or two files for each fixed path, so many files don't slow down the start.
- A route with a parameter, such as `/teas/{name}`, is not checked. There the file wins.
- A route for another method never collides. If a route only answers `HEAD`, the file wins.
- A file that `StaticFiles` leave to the routes, such as `/orders.db`, never collides.
- If a file is added after the start, it wins without a message.
- The file system decides whether a route `/About.html` collides with a file `about.html`. On Windows and macOS it does,
  on Linux it doesn't.
- Routes that are added without `Routes`, such as by `MapGet`, are checked too.

## Rejected

- Routes go ahead of files: a `/{*page}` in a `Closed` would lock the script of the login page.
- A warning in the log: nobody reads it until somebody misses the route.
- A check of each file against each route with a parameter: `/{*page}` matches every file, and it is meant to.
