# Use cases

This page shows how a route can run a use case of [Eluvion](https://github.com/Meerownymous/Eluvion). A use case is one
thing that a user wants to do with the app. We write it as an object that knows nothing about HTTP. If you don't use
Eluvion, your route [calls a method](routes.md#an-answer-for-each-outcome) in its place.

In [A todo app](todo-app.md), we build an app with four routes step by step. You find its code in
[examples/Todos](../examples/Todos/Program.cs).

## A route answers with a use case

> **Ada:** As a user, I want to order tea, and to be told if something is wrong with my order.\
> **Dev:** As a developer, I want to keep everything about HTTP in the route.

We need one more package. It installs Eluvion too:

```bash
dotnet add package AspDeck.Eluvion
```

The package will be released with version 0.7.0. Until then, we
[get the code from GitHub](../README.md#starting-from-scratch).

The input of a use case is called a wish. Here it is a `NewOrder`, and the use case has two outcomes:

```csharp
public sealed record NewOrder(string Item, int Count);
public sealed record Order(Guid Id, string Item, int Count);
public sealed record RefusedCount(int Count);
```

In the route, we say where the wish comes from, and we list an answer for each outcome. Such an answer is called a case
answer:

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

The order of the answers matters: the first answer belongs to the first outcome in the `OneOf`.

| Answer | What it sends |
| --- | --- |
| `Ok200`, `Created201`, `Unprocessable422` | 200, 201 or 422 with the outcome as JSON |
| `NoContent204`, `NotFound404`, `Conflict409` | 204, 404 or 409 without a body |
| [your own answer](routes.md#your-own-value-or-answer), such as `Gone` | what you choose |

| What happens | What the app answers |
| --- | --- |
| A value is missing in the body. | The client gets the [same 400](routes.md#missing-and-wrong-values) as on every other route, and the use case doesn't run. |
| A step throws an exception. | The client gets what you chose in [`OnError`](errors-and-logs.md), or the built-in 500. |

The [description of the app](frontend.md#describe-the-routes-with-openapi) lists the status and the body of each answer.
If two outcomes have the same status, it only shows the body of the later one.

You can't use a `JsonBody` in a `Get` or a `Delete`: the compiler warns you, and the app
[doesn't start](routes.md#values-from-the-body).

A use case of Eluvion doesn't take a `CancellationToken`. It always runs to the end, even if the user leaves the page.

## Each outcome has its answer

> **Ada:** As a user, I want to be told if an item is sold out.\
> **Dev:** As a developer, I want the build to show me every route that has no answer for a new outcome.

Let's say our use case gets a third outcome. It then returns a `OneOf<Order, RefusedCount, SoldOut>`:

```csharp
public sealed record SoldOut(string Item);
```

Now the app doesn't compile until we add a third answer to the route:

```csharp
// 409 without a body, so the client doesn't see the SoldOut.
.Responding(new Created201(), new Unprocessable422(), new Conflict409())
```

| What the use case returns | What you give to `.Responding(…)` |
| --- | --- |
| a plain value, such as an `Order` | one answer: `.Responding(new Ok200())` |
| a `OneOf` with two to six outcomes | one answer for each outcome, in the same order |
| your own class that derives from `OneOfBase` | This doesn't work. Let the use case return the `OneOf` itself. |

If you write one answer for a whole `OneOf`, or one answer too many, your code doesn't compile. But the compiler can't see
if two answers are in the wrong order. `.Responding(new NotFound404(), new Ok200())` compiles, and the client gets a 404 for
an order that exists.

## A function sends the address of a new order

> **Ada:** As a user, I want to open my new order right after I sent it.\
> **Dev:** As a developer, I want to send its address in the `Location` header.

`Created201` doesn't send a `Location` header, because it doesn't know your paths. If you need one, write a function in its
place. The other answers stay as they are:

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

The function gets the first outcome. If your use case has a single outcome, you only write the function.

### A function for each outcome

You can also give `.Responding(…)` a function for every outcome. Each one is a lambda or a method of `TypedResults`:

```csharp
.Responding(
    order => TypedResults.Created($"/orders/{order.Id}", order),
    TypedResults.UnprocessableEntity
)
```

| What you give to `.Responding(…)` | Does it compile? |
| --- | --- |
| a case answer for each outcome | yes |
| a function for the first outcome, and a case answer for each of the others | yes |
| a function for each outcome | yes |
| any other combination | no |

For each case answer, there is a function that does the same. The one for `Created201` also adds the address:

| Case answer | Function |
| --- | --- |
| `new Ok200()` | `TypedResults.Ok` |
| `new Created201()` | `order => TypedResults.Created($"/orders/{order.Id}", order)` |
| `new Unprocessable422()` | `TypedResults.UnprocessableEntity` |
| `new NoContent204()` | `_ => TypedResults.NoContent()` |
| `new NotFound404()` | `_ => TypedResults.NotFound()` |
| `new Conflict409()` | `_ => TypedResults.Conflict()` |

If you write `TypedResults.Conflict` or `TypedResults.NotFound` without the lambda, the app sends the outcome as the body.
`TypedResults.Created` always needs the lambda. Without it, a text would be used as the address.

If you use `TypedResults.Json(order)` or anything from `Results`, the description leaves it out, because the types of these
results don't tell the status.

## A use case is a chain of steps

> **Ada:** As a user, I don't want an order for zero teas in my list.\
> **Dev:** As a developer, I want to read what happens to an order from top to bottom.

`IOrders` is our own interface, and it saves the orders. The use case is a chain of steps:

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

Each step is a small class. If the first step refuses the wish, the others don't run:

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

> **Ada:** As a user, I want to open an order with its link.\
> **Dev:** As a developer, I want the use case to get the id, and only if it is valid.

Here the wish is the `Guid` of an order. The method `Search` of our `IOrders` returns a `OneOf<Order, NoSuchOrder>`:

```csharp
public sealed record NoSuchOrder(Guid Id);

public sealed class OrderSearch(IOrders orders)
    : UseCaseEnvelope<Guid, OneOf<Order, NoSuchOrder>>(id =>
        id.Craft(new FoundOrder(orders))
    );

public sealed class FoundOrder(IOrders orders)
    : CraftEnvelope<Guid, OneOf<Order, NoSuchOrder>>(orders.Search);
```

In the route, we say which placeholder in the path contains the wish:

```csharp
new Get("/orders/{id}",
    new OrderSearch(orders)
        .Taking(new RouteValue<Guid>("id"))
        // 200 with the Order, or 404 without a body.
        .Responding(new Ok200(), new NotFound404())
)
```

A `RouteValue` reads a `Guid`, a number, a date or a text. For an enum, use a [`RouteEnum`](routes.md#an-enum-in-the-path).
The placeholder can also be in the path of a `RouteGroup`.

| What happens | What the app does |
| --- | --- |
| The value can't be read, as in `/orders/tea`. | It answers 400, and the use case doesn't run. |
| The path has no placeholder `{id}`. | It doesn't start, and the message tells you the route and `{id}`. |
| The use case takes another type of value. | It doesn't compile. |
| The type can't be read from a text, such as a `NewOrder`. | It doesn't compile. |

The [description of the app](frontend.md#describe-the-routes-with-openapi) lists the 400. Your use case gets a text exactly
as a function would get it: `Red%20Rose` becomes `Red Rose`, and `tea%2Fgreen` keeps its `%2F`.

### A wish made of one value

If the wish is a record with the id in it, add a function that creates the record:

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

### A wish made of a path value and a body

A use case takes only one wish. If a `Put` takes an id and a body, we write a function that combines them:

```csharp
public sealed record OrderEdit(Guid Id, NewOrder Content);
```

```csharp
new Put("/orders/{id}",
    new OrderEditing(orders)
        .Taking(
            new RouteValue<Guid>("id"),
            new JsonBody<NewOrder>(),
            // We make one wish from the id and the body.
            (id, content) => new OrderEdit(id, content)
        ).Responding(new Ok200(), new NotFound404())
)
```

`OrderEditing` is a use case like `OrderSearch`. It has one step, which changes the order. The function takes one to five
values, in the order of `.Taking(…)`. If the app refuses one of them, neither the function nor the use case runs. If you
have many values, it's often clearer to put them into one record in the body.

## A test runs a use case without a server

> **Ada:** As a user, I want the rules for my orders to still work in each new version.\
> **Dev:** As a developer, I want to test a rule without sending a request.

```csharp
[Fact]
public async Task RefusesCountWithoutServer() =>
    Assert.Equal(
        new RefusedCount(0),
        await new Ordering(new RamOrders())
            .Yield(new NewOrder("Green tea", 0))
    );
```

`RamOrders` keeps the orders in memory. `Yield` runs the chain, and it comes from `Eluvion.UseCase`.

[ADR 0050](adr/0050-a-package-answers-with-a-use-case.md) explains the reasons.
