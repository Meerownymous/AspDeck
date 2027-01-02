# AspDeck.OpenApi

AspDeck.OpenApi adds a description of the routes to your [AspDeck](https://www.nuget.org/packages/AspDeck) app. You find
it at `/openapi.json`, in the format OpenAPI. The package needs .NET 10.

```bash
dotnet add package AspDeck.OpenApi
```

## A whole app

```csharp
using System;
using AspDeck;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.OpenApi;
using AspDeck.Route;
using Microsoft.Extensions.Hosting;
using OneOf;

var teas = new Teas();

await new WebApp(
    new Url("http://localhost:5001"),
    // GET /openapi.json, only in the environment Development.
    new OpenApiDescription(),
    new Routes(
        // The description lists 200 with a Tea, 400 and 404.
        new Get("/teas/{id}")
            .Taking(new RouteValue<int>("id"))
            .Responding(teas.Search, new Ok200(), new NotFound404())
    )
).RunAsync();

public sealed record Tea(int Id, string Name);
public sealed record NoSuchTea(int Id);

public sealed class Teas
{
    public OneOf<Tea, NoSuchTea> Search(int id) =>
        id == 1 ? new Tea(1, "Green tea") : new NoSuchTea(id);
}
```

```bash
ASPNETCORE_ENVIRONMENT=Development dotnet run
npx openapi-typescript http://localhost:5001/openapi.json -o api.ts
```

## Parts

| You want | Code |
| --- | --- |
| to see the closed routes too, in development | `new OpenApiDescription().WithClosed()` |
| the description in every environment, as a route | `new Routes(new OpenApiRoute(), new Get("/teas", () => teas.All()))` |
| to show the description only after a login | `new Closed(login, new OpenApiRoute(), new Get("/teas", () => teas.All()))` |
| to show a closed route to everyone who reads the description | `new Get("/prices", () => teas.Prices()).Described()` |
| to give a route a name | `new Get("/teas", [EndpointName("allTeas")] () => teas.All())` |
| to leave a route out | `new Get("/internal", [ExcludeFromDescription] () => "Green tea")` |

`login` is an `ILogin` such as a `BasicAuthLogin`, and `teas` is your own object. Both attributes are in
`Microsoft.AspNetCore.Routing`.

## Rules

- `OpenApiDescription` is an ingredient, so put it into the `WebApp`. `OpenApiRoute` is a route, so put it into
  `Routes`.
- With `OpenApiDescription`, you get 404 at `/openapi.json` in every environment except Development.
- The description leaves out every route that its reader may not call. To show such a route anyway, add `.Described()`
  to it, or add `.WithClosed()` to the description.
- `.WithClosed()` only works on an `OpenApiDescription`, and `.Described()` works on every route.
- If you put an `OpenApiRoute` into a `RouteGroup`, it only describes the routes of that group.
- If you want the right status in the description, use `TypedResults` or classes such as `Ok200`. The description can't
  see the status of `Results` and `TypedResults.Json`.
- The description never shows the routes of an `OpenIdLogin`, `/health` and files.

## Links

- [Describe the routes with OpenAPI](https://github.com/Meerownymous/AspDeck/blob/main/docs/frontend.md#describe-the-routes-with-openapi)
- [Routes](https://github.com/Meerownymous/AspDeck/blob/main/docs/routes.md)
- [Reference of all classes](https://github.com/Meerownymous/AspDeck/blob/main/docs/reference.md)
