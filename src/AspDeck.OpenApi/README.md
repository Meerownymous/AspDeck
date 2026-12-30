# AspDeck.OpenApi

AspDeck.OpenApi describes the routes of an [AspDeck](https://www.nuget.org/packages/AspDeck) app at `/openapi.json`, in the
format OpenAPI. It needs .NET 10.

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
    // GET /openapi.json, in the environment Development alone.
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

| Want | Code |
| --- | --- |
| closed routes in it too, in development | `new OpenApiDescription().WithClosed()` |
| the description in every environment, as a route | `new Routes(new OpenApiRoute(), new Get("/teas", () => teas.All()))` |
| the description for callers with a login | `new Closed(login, new OpenApiRoute(), new Get("/teas", () => teas.All()))` |
| a closed route in it for every reader | `new Get("/prices", () => teas.Prices()).Described()` |
| a name for a route | `new Get("/teas", [EndpointName("allTeas")] () => teas.All())` |
| a route left out | `new Get("/internal", [ExcludeFromDescription] () => "Green tea")` |

`login` is an `ILogin` such as a `BasicAuthLogin`, and `teas` an object of your own. Both attributes are in
`Microsoft.AspNetCore.Routing`.

## Rules

- `OpenApiDescription` is an ingredient of the `WebApp`. `OpenApiRoute` is a route, inside `Routes`.
- Outside Development `OpenApiDescription` answers 404.
- A route that a reader may not call is missing, unless it has `.Described()` or the description has `.WithClosed()`.
- `.WithClosed()` fits an `OpenApiDescription` alone, and `.Described()` fits every route.
- An `OpenApiRoute` inside a `RouteGroup` has the routes of that group alone.
- Take `Ok200` and its siblings or `TypedResults` for a status. `Results` and `TypedResults.Json` name none.
- `/login`, `/logout`, `/health` and files are left out.

## Links

- [Describe the routes with OpenAPI](https://github.com/Meerownymous/AspDeck/blob/main/docs/frontend.md#describe-the-routes-with-openapi)
- [Routes](https://github.com/Meerownymous/AspDeck/blob/main/docs/routes.md)
- [Reference of all classes](https://github.com/Meerownymous/AspDeck/blob/main/docs/reference.md)
