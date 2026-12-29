# An app describes its routes

## Decision

`AspDeck.OpenApi` describes the routes of an app at `/openapi.json`, in the format OpenAPI 3.1. One line gives it in
development alone, open to everyone:

```csharp
new OpenApiDescription()
```

Elsewhere an app has one or several `OpenApiRoute`. In a `RouteGroup` it describes that group alone.

A route its readers may not call is missing until the app names it:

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

We want to generate the client of a frontend from the routes.

We do not want a partner to read the paths of the staff because a line was forgotten.

## Consequences

- A missing route leaves no schema, tag or login behind.
- Two `Closed` with one login count as two.
- An access without a login says whether it allows a stranger.
- The paths of a login, `/health`, files and the `FallbackPage` stay out.
- Another route at its path keeps an app [from starting](0002-an-app-put-together-wrong-does-not-start.md).
- ASP.NET writes the description at each request, in 27 ms for 300 routes on a laptop.
- A number is a number alone, though a request may send `"3"`.
- OpenAPI cannot tell `/orders/{id:int}` from `/orders/{name}`. The description has one of them, and the log names both.

## Rejected

- Swashbuckle: ASP.NET has a package of its own.
- The description in production by itself: it shows the inside.
- `.WithClosed()` on an `OpenApiRoute`: one word would show all to partners.
- An access as a parameter: `Closed` and `Open` say it.
- A new member of `ILogin`: each login of an app would have to write it.
