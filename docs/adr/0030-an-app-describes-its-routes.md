# An app describes its routes

## Decision

`AspDeck.OpenApi` describes the routes of an app at `/openapi.json`, in OpenAPI 3.1. With one line you get it in
development only, open to everyone:

```csharp
new OpenApiDescription()
```

Elsewhere, an app has one or more `OpenApiRoute`. In a `RouteGroup` it only describes that group.

If its readers may not call a route, it is missing until the app names it:

```csharp
new Closed(login, new Get("/staff", …).Described())
new OpenApiDescription().WithClosed()   // each closed route
```

| What a route needs | What the description names |
| --- | --- |
| a login with an `HttpAuthenticationScheme`, such as `BasicAuthLogin` | that scheme |
| a login by a cookie of ASP.NET, such as `OpenIdLogin` | the name of the cookie |
| any other login | the header `Authorization` |

## Why

We can generate the client of a frontend from the routes.

If we forget a line, a partner must not see the paths of the staff.

## Consequences

- A missing route leaves no schema, tag or login behind.
- Two `Closed` with the same login count as two.
- An access without a login must allow both the reader and a stranger.
- The paths of a login, a `HealthAnswer`, files and the `FallbackPage` are missing.
- If another route has its path, the app [doesn't start](0002-an-app-put-together-wrong-does-not-start.md).
- ASP.NET writes the description for each request, in 27 ms for 300 routes on a laptop.
- A number is only described as a number, though a request may send `"3"`.
- OpenAPI can't tell `/orders/{id:int}` from `/orders/{name}`. The description has one, and the log names both.

## Rejected

- Swashbuckle: ASP.NET has its own package.
- The description in production by default: it shows the app's inside.
- `.WithClosed()` on an `OpenApiRoute`: it would show partners everything.
- An access as a parameter: `Closed` and `Open` already say it.
- A new member of `ILogin`: every login of an app would need it.
