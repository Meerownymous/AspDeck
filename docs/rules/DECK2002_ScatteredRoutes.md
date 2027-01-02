# DECK2002_ScatteredRoutes: Routes with the same first part are in one group

| Tolerant | Harsh |
| --- | --- |
| warning | error |

We want to see in one place what an app has under a path. So routes that begin with the same part are in one
`RouteGroup`, even if they have different logins.

```csharp
// Breaks the rule
new Routes(
    new Closed(
        shopLogin,
        new Post("/teas/orders", (NewOrder order) => orders.Add(order))
    ),
    new Closed(
        guestLogin,
        new Get("/teas", () => teas.All())
    )
)

// Follows it
new Routes(
    new RouteGroup("/teas",
        new Closed(
            shopLogin,
            new Post("/orders", (NewOrder order) => orders.Add(order))
        ),
        new Closed(
            guestLogin,
            new Get("/", () => teas.All())
        )
    )
)
```

## What it reports

- Two or more routes of one app or one route class that begin with the same part, such as `/teas` and `/teas/{id}`
- Routes inside a `RouteGroup` that share the next part
- A route in a class of your project: `new TeaRoutes(teas)` counts with the routes of the class

It reports them once, at the path of the second route. Paths count as equal without regard to case or to a `/` at the
end, just as in ASP.NET.

## What passes

- Paths that begin with a value, such as `/{id}/orders`
- A path that the compiler doesn't know, such as one from a parameter
- A `Closed`, `Open` or `Limited` with routes of several paths, because you would have to split it. A split `Limited`
  would count twice.
- A `RouteGroup` with an `OpenApiRoute`, because this route describes every route of its group
- A block with a route that the rule doesn't know, such as an `AsRoute` or a class from a package

## What a caller sees

| What | After the routes are in a group |
| --- | --- |
| an address, with or without a `/` at the end | the same answer |
| a route in a `Closed` | the same login, whose own pages keep their paths |
| an unknown path | still a 404 |

In the description with OpenAPI, the paths may come in another order. If two routes have the same name there, the number
behind the name may move to the other one.
