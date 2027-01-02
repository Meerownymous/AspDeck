# DECK2004_BusyLambda: A lambda of an app only fills a wish

| Tolerant | Harsh |
| --- | --- |
| warning | error |

The lambda in `.Taking(…)` makes the wish from the values of the request. If it also decides something, the logic is in
two places. A test of the use case then misses a part of it.

```csharp
// Breaks the rule
new OrdersByPeriod(orders)
    .Taking(
        new QueryValue<int>("days", 7),
        days => new(TimeSpan.FromDays(days > 365 ? 365 : days))
    )

// Follows it
new OrdersByPeriod(orders)
    .Taking(
        new QueryValue<int>("days", 7).Ranged(1, 365),
        days => new(TimeSpan.FromDays(days))
    )
```

## What it reports

- A lambda in `.Taking(…)` of `AspDeck.Eluvion` with a block of statements
- A lambda there with a decision, such as `?:`, `switch`, `??` or a comparison
- Any lambda that asks a memory of [Apia](https://github.com/Meerownymous/Apia)

It looks at everything you pass to a `WebApp`, and at what a class of yours passes to its `IngredientEnvelope` or
`RouteEnvelope`. It reports each lambda in `.Taking(…)` once, at its first decision.

## What passes

- A lambda that fills the wish with values of the request or with settings
- A function that answers a request, such as `new Get("/hello", () => "Hello")`, even with a decision or a block
- A function in `.Responding(…)`, `Roles`, `OnError`, `LazyIngredient` or another class of AspDeck
- A lambda in `.Taking(…)` that calls a method of your own, because the rule doesn't know what the method does
