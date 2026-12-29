# Middleware

This page shows how to add middleware of ASP.NET. The [tea shop guide](tea-shop.md#our-own-ingredient-adds-what-is-missing) has a first example.

## Places

> **Ada:** As a user, I do not want another website to show my orders in a frame.\
> **Dev:** As a developer, I want one piece of code to act on many requests.

Middleware is such a piece: a step on the way of a request to its route.

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    new Routes(new Get("/orders", () => "Green tea")),
    new AsIngredient(
        // It runs ahead of the routes, wherever it stands in the list.
        Place.BeforeFiles,
        app => app.Use((context, next) =>
        {
            // The browser keeps this answer out of every frame.
            context.Response.Headers.XFrameOptions = "DENY";
            return next(context);
        })
    )
)
```

Middleware picks one of three places, and a request passes them in this order:

| Place | What the middleware sees |
| --- | --- |
| `BeforeFiles` | every request that no earlier ingredient answers, before the app chooses its route |
| `BeforeLogin` | each request no file answers |
| `BeforeRoute` | each request that the [limit](production.md#limit-requests) and the login let through |

The ingredients that answer earlier are `Health`, [`Https`](production.md#https) and
[`AllowedOrigins`](frontend.md#call-the-app-from-another-website). `app.Use` comes from `Microsoft.AspNetCore.Builder`.

Two ingredients at one place run in
[no promised order](adr/0001-an-ingredient-names-its-place.md). `JoinedIngredient` keeps the order of those it is
given.
