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

The input of a use case is called a wish. Our use case `Ordering` has two outcomes, a `PlacedOrder` and a `RefusedCount`.
The wish and the good outcome are [records inside the use case](#a-use-case-is-a-chain-of-steps), and a refusal is a record
of its own:

```csharp
// Inside the use case Ordering.
public sealed record Wish(string Item, int Count);
public sealed record PlacedOrder(Guid Id);

// On its own, because other use cases may refuse for the same reason.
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
        .Taking(new JsonBody<Ordering.Wish>())
        // 201 with the PlacedOrder, or 422 with the RefusedCount.
        .Responding(new Created201(), new Unprocessable422())
)
```

The order of the answers matters: the first answer belongs to the first outcome in the `OneOf`.

| Answer | What it sends |
| --- | --- |
| `Ok200`, `Created201`, `Unprocessable422` | 200, 201 or 422 with the outcome as JSON |
| `NoContent204`, `NotFound404`, `Conflict409`, `Unavailable503` | 204, 404, 409 or 503 without a body |
| [your own answer](routes.md#your-own-value-or-answer), such as `Gone` | what you choose |

| What happens | What the app answers |
| --- | --- |
| A value is missing in the body. | The client gets the [same 400](routes.md#missing-and-wrong-values) as on every other route, and the use case doesn't run. |
| A step throws an exception. | The client gets what you chose in [`OnError`](errors-and-logs.md), or the built-in 500. |

The [description of the app](frontend.md#describe-the-routes-with-openapi) lists the status and the body of each answer.
If two outcomes have the same status, it only shows the body of the later one.

You can't use a `JsonBody` in a `Get` or a `Delete`: the compiler warns you, and the app
[doesn't start](routes.md#values-from-the-body).

If the user leaves the page, each step of the use case is told through its `CancellationToken`.

## Each outcome has its answer

> **Ada:** As a user, I want to be told if an item is sold out.\
> **Dev:** As a developer, I want the build to show me every route that has no answer for a new outcome.

Let's say our use case gets a third outcome. It then returns a `OneOf<PlacedOrder, RefusedCount, SoldOut>`:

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
| a plain value, such as a `PlacedOrder` | one answer: `.Responding(new Ok200())` |
| a `OneOf` with two to six outcomes | one answer for each outcome, in the same order |
| your own class that derives from `OneOfBase` | This doesn't work. Let the use case return the `OneOf` itself. |

If each outcome has a [usual answer](#the-usual-answer-to-an-outcome), you leave out `.Responding(…)`.

If you write one answer for a whole `OneOf`, or one answer too many, your code doesn't compile. But the compiler can't see
if two answers are in the wrong order. `.Responding(new NotFound404(), new Ok200())` compiles, and the client gets a 404 for
an order that exists.

## The usual answer to an outcome

> **Ada:** As a user, I want to read why the shop refuses my order.\
> **Dev:** As a developer, I don't want to repeat the same 404 at each route.

AspDeck brings along the package [Replycate](https://github.com/Meerownymous/Replycate), which has the outcomes that most
apps need. Each of them has a usual answer, and so has a plain value. The route then only says where the wish comes from:

```csharp
// The use case returns a OneOf<ShownOrder, NoSuch<Guid>>.
new Get("/orders/{id}",
    new OrderSearch(orders)
        // 200 with the ShownOrder, or 404 with the id.
        .Taking(new RouteValue<Guid>("id"))
)
```

| Good outcome | Usual answer |
| --- | --- |
| a plain value, such as a `PlacedOrder` | 200 with the value as JSON |
| `Done` | 200 without a body |
| `Created<PlacedOrder>` | 201 with the `PlacedOrder` as JSON |
| `Accepted<Guid>` | 202 with the `Guid` as JSON |

| Refusal | Usual answer |
| --- | --- |
| `NoSuch` | 404 |
| `Expired` | 410 |
| `Unacceptable` | 422 |
| `Forbidden` | 403 |
| `Conflict`, `Incomplete` | 409 |
| `TooMany` | 429 |
| `Unavailable` | 503 |

The client gets the content of the refusal, and the
[description of the app](frontend.md#describe-the-routes-with-openapi) lists it:

| Refusal | Body |
| --- | --- |
| `new Conflict("The order is on its way.")` | this text |
| `new NoSuch<Guid>(id)` | the id as JSON |
| `new Conflict()` | none |

A content only sends what its declared class has. If you put a `PricedTea` into a `NoSuch<Tea>`, its price stays in the
app.

A `OneOf` can have only one plain outcome, because the app can't tell which of two is the good one. For a `PlacedOrder`
beside a `RefusedCount`, name the answers.

### Another answer on one route

With `.Responding(…)`, a route names its own answers. If the refusals come last in the `OneOf`, you can leave out their
answers:

```csharp
// The use case returns a OneOf<ShownOrder, NoSuch<Guid>, Conflict>.
.Responding(new Ok200(), new JsonCaseAnswer(410))
```

Here `NoSuch` gets a 410 with the id, and `Conflict` keeps its 409.

You can also write a function for each outcome. In the function of a refusal, send its content, because the refusal
itself is an empty object in JSON:

```csharp
// The use case returns a OneOf<ShownOrder, NoSuch<Guid>>.
.Responding(
    order => TypedResults.Ok(order.Item),
    noSuch => TypedResults.NotFound(noSuch.Content())
)
```

### Another answer for the whole app

The ingredient `RefusalAnswers` changes the answer on every route that doesn't name its own:

```csharp
using AspDeck.Feature;
using AspDeck.Http;
using AspDeck.Ingredient;
using Replycate;

new RefusalAnswers(
    // Each NoSuch gets a 404 without a body.
    new AnswerTo<NoSuch>(new NotFound404())
)
```

This also counts for a `NoSuch<Guid>`, unless you add an `AnswerTo<NoSuch<Guid>>`. The other refusals keep their usual
answer.

### A refusal of your own

If a refusal of your app is an ordinary record, each route names its answer. To answer it in one place, let it implement
`IRefusal`:

```csharp
public readonly struct SoldOut(string item) : IRefusal
{
    public object Content() => item;
}
```

```csharp
new RefusalAnswers(
    // 409 with the item.
    new AnswerTo<SoldOut>(new ContentCaseAnswer(409))
)
```

`ContentCaseAnswer` sends a text as it is and everything else as JSON.

| What is missing | What happens |
| --- | --- |
| the answer to a second plain outcome, without `.Responding(…)` | The app doesn't start, and the analyzer reports the error `DECK1003_UnansweredRefusal`. |
| the answer to a plain outcome, in `.Responding(…)` | It doesn't compile. |
| the answer to an `IRefusal` of your own | The app doesn't start, and the analyzer reports the error `DECK1003_UnansweredRefusal`. |

The analyzer only looks for the answer to an `IRefusal` in an app that is a single project. If the project references
another one that uses AspDeck, a missing answer only shows when the app starts. The same goes if your code takes an
ingredient, a route or a login as a parameter, or registers an `ICaseAnswer` itself.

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
        .Taking(new JsonBody<Ordering.Wish>())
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
| one of the first two without answers to the refusals at the end | yes |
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
    : UseCaseEnvelope<
        Ordering.Wish,
        OneOf<Ordering.PlacedOrder, RefusedCount>
    >(wish =>
        wish
            .VerifiedAgainst(new CountBelowOne())
            .Craft(new WishAsOrder())
            .Effect(new InOrders(orders))
            .Craft(new OrderAsPlaced())
    )
{
    public sealed record Wish(string Item, int Count);
    public sealed record PlacedOrder(Guid Id);
}
```

You see at a glance what goes in and what comes out. What `IOrders` saves is a third record, and it never leaves the use
case. Otherwise every client would also get each value that we add to it later:

```csharp
public sealed record Order(Guid Id, string Item, int Count);
```

The package [Eluvion.Snippers.Harsh](https://www.nuget.org/packages/Eluvion.Snippers.Harsh) checks this in the build. It
needs the name of your stored record in the `.editorconfig`, as in
[A todo app](todo-app.md#the-use-cases-know-nothing-about-http).

Each step is a small class. If the first step refuses the wish, the others don't run:

```csharp
using Eluvion.Craft;
using Eluvion.Effect;
using OneOf;
using Tonga;

public sealed class CountBelowOne()
    : CraftEnvelope<
        Ordering.Wish,
        IOptional<OneOf<Ordering.PlacedOrder, RefusedCount>>
    >(
        new ConditionalCraft<
            Ordering.Wish,
            OneOf<Ordering.PlacedOrder, RefusedCount>
        >(
            wish => wish.Count < 1,
            wish => new RefusedCount(wish.Count)
        )
    );

public sealed class WishAsOrder()
    : CraftEnvelope<Ordering.Wish, Order>(wish =>
        new Order(Guid.NewGuid(), wish.Item, wish.Count)
    );

public sealed class InOrders(IOrders orders)
    : EffectEnvelope<Order>(orders.Save);

public sealed class OrderAsPlaced()
    : CraftEnvelope<Order, OneOf<Ordering.PlacedOrder, RefusedCount>>(
        order => new Ordering.PlacedOrder(order.Id)
    );
```

## A wish comes from the path

> **Ada:** As a user, I want to open an order with its link.\
> **Dev:** As a developer, I want the use case to get the id, and only if it is valid.

Here the wish is the `Guid` of an order. The method `Search` of our `IOrders` returns a `OneOf<Order, NoSuchOrder>`:

```csharp
public sealed record NoSuchOrder(Guid Id);

public sealed class OrderSearch(IOrders orders)
    : UseCaseEnvelope<
        Guid,
        OneOf<OrderSearch.ShownOrder, NoSuchOrder>
    >(id =>
        id
            .Craft(new FoundOrder(orders))
            .Craft(new OrderAsShown())
    )
{
    public sealed record ShownOrder(string Item, int Count);
}

public sealed class FoundOrder(IOrders orders)
    : CraftEnvelope<Guid, OneOf<Order, NoSuchOrder>>(orders.Search);

public sealed class OrderAsShown()
    : CraftEnvelope<
        OneOf<Order, NoSuchOrder>,
        OneOf<OrderSearch.ShownOrder, NoSuchOrder>
    >(found =>
        found.MapT0(order =>
            new OrderSearch.ShownOrder(order.Item, order.Count)
        )
    );
```

In the route, we say which placeholder in the path contains the wish:

```csharp
new Get("/orders/{id}",
    new OrderSearch(orders)
        .Taking(new RouteValue<Guid>("id"))
        // 200 with the ShownOrder, or 404 without a body.
        .Responding(new Ok200(), new NotFound404())
)
```

A `RouteValue` reads a `Guid`, a number, a date or a text, and a [`QueryValue`](routes.md#a-value-from-the-query) does the
same for the query. For an enum, use a [`RouteEnum`](routes.md#an-enum-in-the-path).
The placeholder can also be in the path of a `RouteGroup`.

| What happens | What the app does |
| --- | --- |
| The value can't be read, as in `/orders/tea`. | It answers 400, and the use case doesn't run. |
| The path has no placeholder `{id}`. | It doesn't start, and the message tells you the route and `{id}`. |
| The use case takes another type of value. | It doesn't compile. |
| The type can't be read from a text, such as a `Wish`. | It doesn't compile. |

The [description of the app](frontend.md#describe-the-routes-with-openapi) lists the 400. Your use case gets a text exactly
as a function would get it: `Red%20Rose` becomes `Red Rose`, and `tea%2Fgreen` keeps its `%2F`.

### A wish made of one value

If the wish is a record with the id in it, add a function that creates the record. C# knows its class from the use
case, so `new(…)` is enough:

```csharp
// Inside the use case OrderClosing.
public sealed record Wish(Guid Id);
```

```csharp
new Post("/orders/{id}/close",
    new OrderClosing(orders)
        .Taking(new RouteValue<Guid>("id"), id => new(id))
        .Responding(new Ok200(), new NotFound404())
)
```

`OrderClosing` is a use case like `OrderSearch`.

### A wish made of a path value and a body

A use case takes only one wish. If a `Put` takes an id and a body, we write a function that combines them. What
the body has is a record inside the wish:

```csharp
// Inside the use case OrderEditing.
public sealed record Wish(Guid Id, Wish.NewContent Content)
{
    public sealed record NewContent(string Item, int Count);
}
```

```csharp
new Put("/orders/{id}",
    new OrderEditing(orders)
        .Taking(
            new RouteValue<Guid>("id"),
            new JsonBody<OrderEditing.Wish.NewContent>(),
            // We make one wish from the id and the body.
            (id, content) => new(id, content)
        ).Responding(new Ok200(), new NotFound404())
)
```

`OrderEditing` is a use case like `OrderSearch`. It has one step, which changes the order. The function takes one to five
values, in the order of `.Taking(…)`. If the app refuses one of them, neither the function nor the use case runs. If you
have many values, it's often clearer to put them into one record in the body.

The package [AspDeck.Snippers](../src/AspDeck.Snippers/README.md) checks two things about this in the build:

| Rule | What it reports |
| --- | --- |
| [`DECK2003_ExposedStep`](rules/DECK2003_ExposedStep.md) | a route contains a step, a chain or a retry of Eluvion |
| [`DECK2004_BusyLambda`](rules/DECK2004_BusyLambda.md) | the function does more than fill the wish |

## A hoster asks if the app works

> **Ada:** As a user, I want the shop to come back by itself after a failure.\
> **Dev:** As a developer, I want a check of the database that reads like every other route.

The route for your [hoster](production.md#health-checks) can also run a use case. The check needs nothing from the
request, so it has no wish, and the route takes it as it is:

```csharp
// 200 without a body, or 503 with the text.
new Get("/health", new DatabaseCheck(database))
    .Unredirected()
    .Unlimited()
```

A use case without a wish only names its outcome. If the database throws or needs more than three seconds, that is an
`Unavailable`:

```csharp
public sealed class DatabaseCheck(IDatabase database)
    : UseCaseEnvelope<OneOf<Done, Unavailable>>(start =>
        start.CraftOrElse(
            new DatabaseAnswer(database),
            (Exception _) =>
                new Unavailable("The database does not answer.")
        )
    );

public sealed class DatabaseAnswer(IDatabase database)
    : CraftEnvelope<ValueTuple, Done>(async (_, cancel) =>
    {
        await database.Ping(cancel)
            .WaitAsync(
                TimeSpan.FromSeconds(3),
                cancel
            );
        return new Done();
    });
```

`IDatabase` is our own interface, and `Ping` sends the database a small query.

### The log says why it failed

> **Ada:** As a user, I want somebody to find out quickly why the shop is down.\
> **Dev:** As a developer, I want to see whether the password is wrong or the database is gone.

The hoster only gets "The database does not answer." The reason belongs into the log. A `FailureLog` writes it there. We
add it to the app and pass it to the use case:

```csharp
using AspDeck.Eluvion;

var log = new FailureLog("database check");

new WebApp(
    new Url("http://localhost:5001"),
    log,
    new Routes(
        new Get("/health", new DatabaseCheck(database, log))
            .Unredirected()
            .Unlimited()
    )
)
```

For the use case, the log is an effect that takes an exception. So the check keeps the exception for one more step:

```csharp
public sealed class DatabaseCheck(
    IDatabase database, IEffect<Exception> log
)
    : UseCaseEnvelope<OneOf<Done, Unavailable>>(start =>
        start
            .CraftOrElse(
                new DatabaseAnswer(database),
                (Exception failure) => failure
            ).Effect(new LoggedFailure(log))
            .Craft(new AnswerAsHealth())
    );

public sealed class LoggedFailure(IEffect<Exception> log)
    : EffectEnvelope<OneOf<Done, Exception>>((answer, cancel) =>
        answer.Match(
            _ => Task.CompletedTask,
            failure => log.Act(failure, cancel)
        )
    );

public sealed class AnswerAsHealth()
    : CraftEnvelope<
        OneOf<Done, Exception>,
        OneOf<Done, Unavailable>
    >(answer =>
        answer.MapT1(_ =>
            new Unavailable("The database does not answer.")
        )
    );
```

`IEffect` is in `Eluvion`, and `EffectEnvelope` is in `Eluvion.Effect`. If the password is wrong, the log has this error:

```text
The database check failed: PostgresException 28P01
```

| What the line has | Example |
| --- | --- |
| the class of the exception and of each one inside it | `NpgsqlException, SocketException` |
| the SQL state, if a database refused something | `28P01` for a wrong password in Postgres |

**It never has the message of an exception**, because that can contain an address, a user or a password.

| What happens | What you see |
| --- | --- |
| the `FailureLog` isn't in the app, and the check fails | The route returns 500. The log has an exception that tells you to add it, with the same kinds. |
| the same `FailureLog` is in two apps, or its name is empty | The app [doesn't start](adr/0002-an-app-put-together-wrong-does-not-start.md). |
| a check fails again and again | The log gets one line for each request. |

In a test without an app, pass your own effect to the use case, such as
`new AsEffect<Exception>(failure => failures.Add(failure))`.

A use case can also run [without a request](cycles.md#let-a-use-case-do-the-work), for example every night.

## A test runs a use case without a server

> **Ada:** As a user, I want the rules for my orders to still work in each new version.\
> **Dev:** As a developer, I want to test a rule without sending a request.

```csharp
[Fact]
public async Task RefusesCountWithoutServer() =>
    Assert.Equal(
        new RefusedCount(0),
        await new Ordering(new RamOrders())
            .Yield(new Ordering.Wish("Green tea", 0))
    );
```

`RamOrders` keeps the orders in memory. `Yield` runs the chain, and it comes from `Eluvion.UseCase`.

[ADR 0057](adr/0057-a-common-outcome-has-a-usual-answer.md) explains the reasons.
