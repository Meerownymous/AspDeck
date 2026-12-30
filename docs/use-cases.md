# Use cases

This page shows a route that answers with a use case of [Eluvion](https://github.com/Meerownymous/Eluvion). A use case is
one thing a user wants of the app, as an object that knows nothing about HTTP. An app without Eluvion
[names a method](routes.md#an-answer-for-each-outcome) in its place.

[A todo app](todo-app.md) grows from no route to four, and
[examples/Todos](../examples/Todos/Program.cs) has its code.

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

The route says where the wish comes from, and names a case answer for each outcome:

```csharp
using AspDeck.Eluvion;
using AspDeck.Http;
using AspDeck.Route;

new Post("/orders",
    new Ordering(orders)
        // The JSON body is the wish.
        .Taking(new JsonBody<NewOrder>())
        // 201 with the Order, or 422 with the RefusedCount.
        .Responding(new Created201(), new Unprocessable422())
)
```

The order of the answers counts: the first one is for the first outcome of the `OneOf`.

| Answer | What it sends |
| --- | --- |
| `Ok200`, `Created201`, `Unprocessable422` | 200, 201 or 422 with the outcome as JSON |
| `NoContent204`, `NotFound404`, `Conflict409` | 204, 404 or 409 without a body |
| [one of our own](routes.md#a-value-or-an-answer-of-our-own), such as `Gone` | what we choose |

| What happens | What the app answers |
| --- | --- |
| the body lacks a value | the [same 400](routes.md#missing-and-wrong-values) as at every other route, and the use case does not run |
| a step throws an exception | what [`OnError`](errors-and-logs.md) says, or the built-in 500 |

The [description of the app](frontend.md#describe-the-routes-with-openapi) lists the status and the body of each answer.
If two outcomes share a status, it shows the body of the later one.

A `Get` or a `Delete` takes no `JsonBody`: the compiler warns, and the app
[does not start](routes.md#values-from-the-body).

A use case of Eluvion takes no `CancellationToken`. It runs to its end, also if the user leaves.

## Each outcome has its answer

> **Ada:** As a user, I want to hear if an item is sold out.\
> **Dev:** As a developer, I want the build to show me each route that lacks a new outcome.

If our use case gets a third outcome, it gives a `OneOf<Order, RefusedCount, SoldOut>`:

```csharp
public sealed record SoldOut(string Item);
```

The app then does not compile until the route has a third answer:

```csharp
// 409 without a body, so the SoldOut stays in the app.
.Responding(new Created201(), new Unprocessable422(), new Conflict409())
```

| What the use case gives | What `.Responding(…)` takes |
| --- | --- |
| a plain value, such as an `Order` | one answer: `.Responding(new Ok200())` |
| a `OneOf` of two to six outcomes | one answer for each, in their order |
| a class of ours that derives from `OneOfBase` | nothing, so the use case gives the `OneOf` itself |

One answer for a whole `OneOf` does not compile, and neither does one too many. The compiler cannot see two answers in
the wrong order: `.Responding(new NotFound404(), new Ok200())` compiles, and an order gets a 404.

## A function sends the address of a new order

> **Ada:** As a user, I want to open my new order right after I sent it.\
> **Dev:** As a developer, I want its address in the header `Location`.

`Created201` sends no `Location`, for it does not know our paths. A function in its place does, and the other answers stay:

```csharp
using AspDeck.Eluvion;
using AspDeck.Http;
using AspDeck.Route;
using Microsoft.AspNetCore.Http;

new Post("/orders",
    new Ordering(orders)
        .Taking(new JsonBody<NewOrder>())
        .Responding(
            // 201 with the order and its address.
            order => TypedResults.Created($"/orders/{order.Id}", order),
            // 422 with the RefusedCount.
            new Unprocessable422()
        )
)
```

The function gets the first outcome. A use case with a single outcome takes the function alone.

### A function for each outcome

`.Responding(…)` takes a function for every outcome too, a lambda or a method of `TypedResults`:

```csharp
.Responding(
    order => TypedResults.Created($"/orders/{order.Id}", order),
    TypedResults.UnprocessableEntity
)
```

| What `.Responding(…)` takes | Does it compile? |
| --- | --- |
| a case answer for each outcome | yes |
| a function for the first outcome, a case answer for each other one | yes |
| a function for each outcome | yes |
| any other combination | no |

Each case answer has a matching function, and the one of `Created201` adds the address:

| Case answer | Function |
| --- | --- |
| `new Ok200()` | `TypedResults.Ok` |
| `new Created201()` | `order => TypedResults.Created($"/orders/{order.Id}", order)` |
| `new Unprocessable422()` | `TypedResults.UnprocessableEntity` |
| `new NoContent204()` | `_ => TypedResults.NoContent()` |
| `new NotFound404()` | `_ => TypedResults.NotFound()` |
| `new Conflict409()` | `_ => TypedResults.Conflict()` |

`TypedResults.Conflict` without the lambda sends the outcome as body, and so does `TypedResults.NotFound`.
`TypedResults.Created` needs the lambda, for as a method it reads a text as the address.

The description leaves out `TypedResults.Json(order)` and every result of `Results`, for their classes name no status.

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

## A wish comes from the path

> **Ada:** As a user, I want to open one order by its link.\
> **Dev:** As a developer, I want the use case to get the id, and only a valid one.

Here the wish is the `Guid` of an order, and `Search` of our `IOrders` gives a `OneOf<Order, NoSuchOrder>`:

```csharp
public sealed record NoSuchOrder(Guid Id);

public sealed class OrderSearch(IOrders orders)
    : UseCaseEnvelope<Guid, OneOf<Order, NoSuchOrder>>(id =>
        id.Craft(new FoundOrder(orders))
    );

public sealed class FoundOrder(IOrders orders)
    : CraftEnvelope<Guid, OneOf<Order, NoSuchOrder>>(orders.Search);
```

The route names the placeholder that holds the wish:

```csharp
new Get("/orders/{id}",
    new OrderSearch(orders)
        .Taking(new RouteValue<Guid>("id"))
        // 200 with the Order, or 404 without a body.
        .Responding(new Ok200(), new NotFound404())
)
```

A `RouteValue` holds a `Guid`, a number, a date or a text, and a [`RouteEnum`](routes.md#an-enum-in-the-path) holds an enum.
The placeholder may also stand in the path of a `RouteGroup`.

| What happens | What the app does |
| --- | --- |
| the value cannot be read, such as `/orders/tea` | it answers 400, and the use case does not run |
| the path has no placeholder `{id}` | it does not start, and the message names the route and `{id}` |
| the use case takes another kind of value | it does not compile |
| no text can become the value, such as a `NewOrder` | it does not compile |

The [description of the app](frontend.md#describe-the-routes-with-openapi) lists the 400. A text arrives as a function
gets it: `Red%20Rose` is `Red Rose`, and `tea%2Fgreen` keeps its `%2F`.

### A wish made of one value

If the wish is a record that holds the id, a function makes it:

```csharp
public sealed record OrderToClose(Guid Id);
```

```csharp
new Post("/orders/{id}/close",
    new OrderClosing(orders)
        .Taking(new RouteValue<Guid>("id"), id => new OrderToClose(id))
        .Responding(new Ok200(), new NotFound404())
)
```

`OrderClosing` is a use case like `OrderSearch`.

### A wish of a path and a body

A use case has one wish. If a `Put` takes an id and a body, a function makes one wish of both:

```csharp
public sealed record OrderEdit(Guid Id, NewOrder Content);
```

```csharp
new Put("/orders/{id}",
    new OrderEditing(orders)
        .Taking(
            new RouteValue<Guid>("id"),
            new JsonBody<NewOrder>(),
            // The id and the body make one wish.
            (id, content) => new OrderEdit(id, content)
        ).Responding(new Ok200(), new NotFound404())
)
```

`OrderEditing` is a use case like `OrderSearch`, whose one step changes the order. The function gets one to five values, in
the order of `.Taking(…)`. If one of them is refused, neither the function nor the use case runs. If they become many, a
record of its own in the body is often clearer.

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

`RamOrders` keeps the orders in memory, and `Yield` of `Eluvion.UseCase` runs the chain.

[ADR 0050](adr/0050-a-package-answers-with-a-use-case.md) has the reasons.
