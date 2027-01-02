# DECK2003_ExposedStep: An app shows use cases, and none of their steps

| Tolerant | Harsh |
| --- | --- |
| warning | error |

The ingredients of an app say what it does, when and for whom. How a use case works belongs in the use case. So the
ingredients contain no step, no chain and no retry of [Eluvion](https://github.com/Meerownymous/Eluvion).

```csharp
// Breaks the rule
new Post("/orders",
    (NewOrder wish, CancellationToken cancel) =>
        new AsSeed<NewOrder>(wish)
            .Craft(new WishAsOrder())
            .Effect(new InOrders(orders))
            .Yield(cancel)
)

// Follows it, because Ordering contains the chain
new Post("/orders",
    new Ordering(orders)
        .Taking(new JsonBody<NewOrder>())
)
```

## What it reports

- A method of Eluvion, such as `Craft`, `Effect`, `RetriedOn` or `Yield`
- An object of Eluvion, such as `new AsSeed<int>(1)`
- A step of your own, such as `new WishAsOrder()`

It looks at everything you pass to a `WebApp`, and at what a class of yours passes to its `IngredientEnvelope` or
`RouteEnvelope`. It reports a chain once, at its last method.

## What passes

- A use case with `.Taking(…)` and `.Responding(…)`, or one in `.Doing(…)`
- A use case without a wish, such as `new Get("/health", new DatabaseCheck(database))`
- The chain inside a use case
- An app without Eluvion
- An ingredient that you create outside of these places, such as in a variable or a method
