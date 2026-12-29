# An app describes its routes

## Decision

The package `AspDeck.OpenApi` describes the routes of an app at `/openapi.json`, in the format OpenAPI 3.1. One line
gives it in development alone, open to everyone:

```csharp
new OpenApiDescription()
```

Elsewhere an app has an `OpenApiRoute` among its routes. A `Closed` or an `Open` around it says who may read it.

| What a route needs | What the description names |
| --- | --- |
| a login with an `HttpAuthenticationScheme`, such as `BasicAuthLogin` | that scheme |
| a login by a cookie of ASP.NET, such as `OpenIdLogin` | the name of the cookie |
| any other login | the header `Authorization` |

## Why

We want to generate the client of a frontend from the routes.

We do not want a stranger to read the paths of the staff because a line was forgotten.

## Consequences

- The description names all routes, closed ones too. Each reader sees all of them.
- The paths of a login, `/health`, files and the `FallbackPage` stay out. Browsers and hosters ask for them.
- As a route it follows `Https`, `RequestLimit` and `AllowedOrigins`.
- Another route at its path keeps the app [from starting](0002-an-app-put-together-wrong-does-not-start.md).
- ASP.NET writes the description anew at each request, which takes 27 ms for 300 routes on an Apple laptop.
- A number is a number alone, though a request may send `"3"`.
- OpenAPI cannot tell `/orders/{id:int}` from `/orders/{name}`. The description has one of them, and the log names both.
- With a `TestLogin` the description names that login alone.

## Rejected

- Swashbuckle: ASP.NET has a package of its own.
- The description in production by itself: it shows the inside.
- An access as a parameter of the ingredient: `Closed` and `Open` say it already.
- A new member of `ILogin`: each login of an app would have to write it.
