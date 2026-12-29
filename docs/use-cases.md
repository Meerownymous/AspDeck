# Use cases

This page shows a route that answers with a use case of [Eluvion](https://github.com/Meerownymous/Eluvion). A use case is
one thing a user wants of the app, as an object that knows nothing about HTTP. An app without Eluvion
[names a method](routes.md#an-answer-for-each-outcome) in its place.

## A route answers with a use case

> **Ada:** As a user, I want to order tea, and to hear if my order cannot be right.\
> **Dev:** As a developer, I want everything about HTTP in the route.

We need one more package, which brings Eluvion along:

```bash
dotnet add package AspDeck.Eluvion
```

The package comes with version 0.7.0. Until then we
[take the code from GitHub](../README.md#starting-from-scratch).

The use case takes a wish, here a `NewOrder`, and has two outcomes:

```csharp
public sealed record NewOrder(string Item, int Count);
public sealed record Order(Guid Id, string Item, int Count);
public sealed record RefusedCount(int Count);
```

The route says where the wish comes from, and how each outcome is sent:

```csharp
using AspDeck.Eluvion;
using AspDeck.Http;

new Post("/orders",
    new Ordering(orders)
        // The JSON body is the wish.
        .Taking(new JsonBody<NewOrder>())
        .Responding(
            // 201 with the order and its address.
            order => TypedResults.Created($"/orders/{order.Id}", order),
            // 422 with the RefusedCount.
            TypedResults.UnprocessableEntity
        )
)
```

The functions have the order of the outcomes in the `OneOf` of the use case. A method such as
`TypedResults.UnprocessableEntity` sends the outcome as JSON, and a lambda sends what we choose. If we forget a function,
the app does not compile.

| What happens | What the app answers |
| --- | --- |
| the body lacks a value | the [same 400](routes.md#missing-and-wrong-values) as at every other route, and the use case does not run |
| a step throws an exception | what [`OnError`](errors-and-logs.md) says, or the built-in 500 |

The [description of the app](frontend.md#describe-the-routes-with-openapi) lists 201 and 422 with their bodies. It leaves
out `TypedResults.Json(order)` and every result of `Results`, for their classes name no status.

A use case of Eluvion takes no `CancellationToken`. It runs to its end, also if the user leaves.

## A use case is a chain of steps

> **Ada:** As a user, I want no order for zero teas in my list.\
> **Dev:** As a developer, I want to read what happens to an order from top to bottom.

`IOrders` is an interface of our own that saves the orders. The use case holds the chain:

```csharp
using Eluvion.Seed;
using Eluvion.UseCase;
using OneOf;

public sealed class Ordering(IOrders orders)
    : UseCaseEnvelope<NewOrder, OneOf<Order, RefusedCount>>(wish =>
        wish
            .VerifiedAgainst(new CountBelowOne())
            .Craft(new WishAsOrder())
            .Effect(new InOrders(orders))
            .Craft(new OrderAsOutcome())
    );
```

Each step is a small class. If the first one refuses the wish, the others do not run:

```csharp
using Eluvion.Craft;
using Eluvion.Effect;
using OneOf;

public sealed class CountBelowOne()
    : CaseEnvelope<NewOrder, OneOf<Order, RefusedCount>>(
        wish => wish.Count < 1,
        wish => new RefusedCount(wish.Count)
    );

public sealed class WishAsOrder()
    : CraftEnvelope<NewOrder, Order>(wish =>
        new Order(Guid.NewGuid(), wish.Item, wish.Count)
    );

public sealed class InOrders(IOrders orders)
    : EffectEnvelope<Order>(orders.Save);

public sealed class OrderAsOutcome()
    : CraftEnvelope<Order, OneOf<Order, RefusedCount>>(
        order => order
    );
```

## A test runs a use case without a server

> **Ada:** As a user, I want the rules for my orders to hold in each new version.\
> **Dev:** As a developer, I want to test a rule without a request.

```csharp
[Fact]
public async Task RefusesCountWithoutServer() =>
    Assert.Equal(
        new RefusedCount(0),
        await new Ordering(new RamOrders())
            .Yield(new NewOrder("Green tea", 0))
    );
```

`RamOrders` keeps the orders in memory. `Yield` comes from `Eluvion.UseCase` and runs the chain.

[ADR 0050](adr/0050-a-package-answers-with-a-use-case.md) has the reasons.
