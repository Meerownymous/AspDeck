# A file leaves a fixed path to its route

## Decision

An app does not start if a file of `StaticFiles` answers the fixed path of a `GET` route. The `index.html` of a folder
answers the path of its folder. The message names both:

```text
The file wwwroot/teas/index.html answers GET /teas ahead of the route GET /teas.
Name another path for the route, or rename the file.
```

## Why

We want to see at once that a route is hidden. A file [goes ahead of a route](0022-a-file-goes-ahead-of-the-login.md), so a
new `teas/index.html` would silence `new Get("/teas", …)` without a word.

## Consequences

- The app asks for one or two files for each fixed path, so many files cost nothing at the start.
- A route with a parameter, such as `/teas/{name}`, is not checked. There the file wins.
- A route for another method never collides. For one with `HEAD` alone the file wins.
- A file that `StaticFiles` leave to the routes, such as `/orders.db`, never collides.
- A file that comes after the start wins without a word.
- The file system decides whether a route `/About.html` meets a file `about.html`. Windows and macOS say yes, Linux says no.
- Routes that come without `Routes`, such as by `MapGet`, count too.

## Rejected

- A route ahead of a file: `/{*page}` in a `Closed` would lock the script of the login page.
- A warning in the log: nobody reads it until the route is missed.
- A check of each file against each route with a parameter: `/{*page}` fits every file, and is meant to.
