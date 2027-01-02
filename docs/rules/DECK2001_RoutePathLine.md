# DECK2001_RoutePathLine: A path stands on the line of its route

| Tolerant | Harsh |
| --- | --- |
| warning | error |

We want to read the verb and the path of a route at one glance. So the path stands on the line where the route begins,
and the answer stands below.

```csharp
// Breaks the rule
new Get(
    "/teas",
    new TeaSearch(teas)
        .Responding(new Ok200())
)

// Follows it
new Get("/teas",
    new TeaSearch(teas)
        .Responding(new Ok200())
)
```

A route that fits on one line stays on it: `new Get("/teas", () => teas.All())`.

## What it reports

- The path of a `Get`, `Post`, `Put`, `Patch`, `Delete` or `RouteGroup` on a line below its `new`
- A path in any form: a text, a constant, a variable, an interpolated string or the result of a call

## What passes

- A function that begins on the line of the path: `new Get("/teas/{id}", (Guid id) =>`
- An `HttpMethodRoute`, because its first argument is the method
- A named path behind another argument: `new Get(answer: all, pattern: "/teas")`
- A route of your own that takes a path
