# Routes

This page has the details of routes and of the JSON they read. The [README](../README.md#sending-data) shows the first ones.

## Values from the path

> **Ada:** As a user, I want to see one of my orders.\
> **Dev:** As a developer, I want a route to say what it answers and nothing about HTTP.

```csharp
public sealed record Order(Guid Id, string Item);
```

```csharp
new Routes(
    // GET /orders/{id} answers with the order as JSON.
    new Get(
        "/orders/{id}",
        (Guid id) => new Order(id, "Green tea")
    )
)
```

The parameter `id` takes the value of `{id}` in the path. The function may answer at once or with a `Task`.

## Stop work nobody waits for

> **Ada:** As a user, I want to leave a slow page and open the next one.\
> **Dev:** As a developer, I want the database to stop reading for a page nobody waits for.

A route function names a `CancellationToken` among its parameters. ASP.NET cancels it once the browser goes away:

```csharp
new Get("/orders", (CancellationToken cancel) => orders.All(cancel))
```

`orders` hands it to the database. The function may take further values beside it. If the read then throws an
`OperationCanceledException`, it [leaves no error in the log](adr/0032-a-call-takes-its-cancellation-token.md).

## Values from the body

> **Ada:** As a user, I want to order something, change it and cancel it.\
> **Dev:** As a developer, I want what the user sends as a value of my own.

The body of a request is the JSON it brings along. A record of our own names its values:

```csharp
public sealed record NewOrder(string Item);
```

```csharp
new Routes(
    // POST /orders reads {"item": "Green tea"} as a NewOrder.
    new Post(
        "/orders",
        (NewOrder order) => new Order(Guid.NewGuid(), order.Item)
    ),
    // PUT /orders/{id} takes the id from the path
    // and the order from the body.
    new Put(
        "/orders/{id}",
        (Guid id, NewOrder order) => new Order(id, order.Item)
    ),
    // DELETE /orders/{id} takes the id alone.
    new Delete("/orders/{id}", (Guid id) => $"Cancelled {id}")
)
```

`Patch` has the form of `Put`, for a change to a part of an order. A record among the parameters of `Post`, `Put` and
`Patch` takes the body.

`Get` and `Delete` take values of the path or the query. The compiler
[warns](adr/0011-an-app-brings-its-analyzer.md) of a record only a body could fill, and the app
[does not start](adr/0002-an-app-put-together-wrong-does-not-start.md) with one. If a client of ours has to send a body
there, a function takes it by `([FromBody] NewOrder order) => …`.

## An answer for each outcome

> **Ada:** As a user, I want to hear if my list has this todo already.\
> **Dev:** As a developer, I want the build to fail if a route forgets an answer.

A route that always answers 200 returns the value and says nothing about HTTP. If a method has several outcomes, it
returns a `OneOf`, which holds one of several values and comes with AspDeck. The method knows nothing about HTTP either.
An unexpected error stays an exception, and [`OnError`](errors-and-logs.md) answers it.

```csharp
public sealed record NewTodo(string Title);
public sealed record Todo(Guid Id, string Title);
public sealed record DuplicateTitle(string Title);
public sealed record NoSuchTodo(Guid Id);

public interface ITodos
{
    OneOf<Todo, DuplicateTitle> Add(NewTodo todo);
    OneOf<Todo, NoSuchTodo> Edit(Guid id, NewTodo todo);
}
```

The route names what it takes, the method, and an answer for each outcome in the order of the `OneOf`:

```csharp
new Routes(
    // 201 with the Todo, or 409.
    new Post("/todos")
        .Taking(new JsonBody<NewTodo>())
        .Responding(todoRepo.Add, new Created201(), new Conflict409()),
    // 200 with the Todo, or 404.
    new Put("/todos/{id}")
        .Taking(new RouteValue<Guid>("id"), new JsonBody<NewTodo>())
        .Responding(todoRepo.Edit, new Ok200(), new NotFound404())
)
```

A `JsonBody` follows the [rules of its record](#rules-for-a-value), as the record of a function does. At a `Get` or a
`Delete` the compiler warns of it, and the app [does not start](#values-from-the-body).

A missing answer, or a method with other parameters, does not compile. A route without a method stops the start. A bad
value gets the [same 400](#missing-and-wrong-values) as at every other route, and the method does not run.

| What a route takes | How we write it |
| --- | --- |
| the JSON body | `new JsonBody<NewTodo>()`, once in a `Post`, `Put` or `Patch` |
| a value of the path, also from a `RouteGroup` | `new RouteValue<Guid>("id")`, for a `Guid`, a number, a date or a text |
| an [enum of the path](#an-enum-in-the-path) | `new RouteEnum<OrderState>("state")` |
| the [`User`](logins.md#the-user) who is logged in | `new LoggedInUser()`, in a `Closed` |
| two to five of them | one behind the other, in the order of the method |
| nothing | `.Taking()` |

If a method takes many values, a record of its own is often clearer.

| Answer | What it sends |
| --- | --- |
| `Ok200`, `Created201`, `Unprocessable422` | 200, 201 or 422 with the value as JSON |
| `NoContent204`, `NotFound404`, `Conflict409` | 204, 404 or 409 without a body |

### An enum in the path

A list of all open orders has the address `/orders/Open`. A `RouteEnum` reads the state by its name:

```csharp
public enum OrderState { Open, Paid, Sent }
```

```csharp
// Order[] InState(OrderState state)
new Get("/orders/{state}")
    .Taking(new RouteEnum<OrderState>("state"))
    .Responding(orders.InState, new Ok200())
```

The method gets only states that we named. The [description](frontend.md#describe-the-routes-with-openapi) lists them. A
function reads more:

| Path | `RouteEnum` | Function `(OrderState state) => …` |
| --- | --- | --- |
| `/orders/Paid` | `Paid` | `Paid` |
| `/orders/paid`, `/orders/Lost` | 400 | 400 |
| `/orders/1` | 400 | `Paid` |
| `/orders/99` | 400 | a state that does not exist |
| `/orders/Open,Paid` | 400 | both numbers as one, here `Paid` |

A `[Flags]` enum takes one name too. A `RouteValue` with an enum, or a `RouteEnum` without one, does not compile.
If a `JsonStringEnumMemberName` renames a state, the description lists the new name. The path still takes the one of C#, as
it does for a function.

### The address of a new todo

`Created201` sends no header `Location`, for it does not know our paths. A function in its place does, and the other answers
stay:

```csharp
new Post("/todos")
    .Taking(new JsonBody<NewTodo>())
    .Responding(
        todoRepo.Add,
        // 201 with the todo and its address.
        todo => TypedResults.Created($"/todos/{todo.Id}", todo),
        // 409 without a body.
        new Conflict409()
    )
```

The function gets the first outcome and gives a typed result, such as [a redirect or a file](#a-redirect-a-file-or-a-text-with-a-status).
The [description](frontend.md#describe-the-routes-with-openapi) leaves out `TypedResults.Json(todo)` and every result of
`Results`, for their classes name no status.

Only the first of two to six outcomes takes a function. A method with a single outcome takes the function alone:

```csharp
// Order Add(NewOrder order)
new Post("/orders")
    .Taking(new JsonBody<NewOrder>())
    .Responding(
        orders.Add,
        // 201 with the order and its address.
        order => TypedResults.Created($"/orders/{order.Id}", order)
    )
```

One function for a `OneOf` does not compile. A method that returns nothing takes [an answer](#a-method-that-returns-nothing), for a
function has nothing to read there. `TypedResults` comes from `Microsoft.AspNetCore.Http`.

### A method that returns nothing

A `void` method, or one with a plain `Task`, takes one answer:

```csharp
// void Clear()
new Delete("/todos")
    .Taking()
    // 204 without a body.
    .Responding(todoRepo.Clear, new NoContent204())
```

The app sends the answer once the method is done. If the method throws, the caller gets a 500.

The answer has no body, so `NotFound404`, `Conflict409` and [one of our own](#a-value-or-an-answer-of-our-own) made of an
`EmptyCaseAnswer` fit too. An answer that describes a body, such as `Ok200` or `Created201`, stops the start here. Two answers
do not compile.

### The method

It returns its outcome or a `Task` of it, or [nothing](#a-method-that-returns-nothing). A plain value is a single
outcome: `.Responding(todoRepo.All, new Ok200())`. A method with a `Task` may have a `CancellationToken` as its last
parameter.

| The method | What we do |
| --- | --- |
| exists with and without a token | we write a lambda, for C# cannot choose |
| gives a `ValueTask`, which stops the build or the start | we write a lambda: `() => todoRepo.Save().AsTask()` |
| is `async void` | we let it return a `Task`, for nobody can wait for it |
| takes its values in another order | we write a lambda: `(id, todo) => todoRepo.Edit(todo, id)` |

### The namespaces

| Namespace | What we use from it |
| --- | --- |
| `AspDeck.Http` | `JsonBody`, `RouteValue`, `RouteEnum`, `LoggedInUser`, `Ok200`, `NotFound404` and the other answers |
| `Microsoft.AspNetCore.Mvc` | `FromQuery`, for a value of our own |
| `OneOf` | `OneOf` |

### A value or an answer of our own

A `ParameterRequestValue` takes what a function of a route could take, such as a value of the query:

```csharp
// 3 for /todos?page=3, and 1 for /todos.
public sealed class PageNumber()
    : RequestValueEnvelope<int>(
        new ParameterRequestValue<int>(keep =>
            (HttpContext request, [FromQuery] int page = 1) =>
                keep(request, page)
        )
    );
```

`.Taking(new PageNumber())` then gives the number to the method. A page that is no number gets a 400, as at a function.

An answer of our own names its status:

```csharp
public sealed class Gone() : CaseAnswerEnvelope(new EmptyCaseAnswer(410));
```

[ADR 0049](adr/0049-a-route-names-an-answer-for-each-outcome.md) has the reasons.

## A redirect, a file or a text with a status

> **Ada:** As a user, I want to download my invoice.\
> **Dev:** As a developer, I want to send every answer that ASP.NET has.

If no [answer of AspDeck](#an-answer-for-each-outcome) fits, a function returns a typed result of ASP.NET, made by
`TypedResults`. If it has several, it names them once in a `Results<…>`, ahead of its parameters:

```csharp
new Routes(
    // 302 to the products.
    new Get("/teas", () => TypedResults.Redirect("/products")),
    // The invoice as a file, or 404 with a text.
    new Get("/invoices/{id}",
        Results<PhysicalFileHttpResult, ContentHttpResult> (Guid id) =>
            invoices.Has(id)
                ? TypedResults.PhysicalFile(invoices.Path(id))
                : TypedResults.Text("No such invoice.", statusCode: 404)
    )
)
```

`invoices` is an object of our own. `Results<…>` takes two to six results, and one it does not list fails the build. In an `async` function it is
`async Task<Results<…>> (Guid id) => …`. If the first outcome alone needs this, a
[function beside the other answers](#the-address-of-a-new-todo) is shorter.

`Results<…>` and the results come from `Microsoft.AspNetCore.Http.HttpResults`, and `TypedResults` from
`Microsoft.AspNetCore.Http`. The
[description](frontend.md#describe-the-routes-with-openapi) names a 200 for a redirect, a file or a text, whatever the status is.
[ADR 0042](adr/0042-a-route-names-http-only-for-another-status-than-200.md) says which form fits which case.

## A list without a function

> **Ada:** As a user, I want to see the order that came in a second ago.\
> **Dev:** As a developer, I want to hand my list to the route as it is.

A `Get` takes an `IAsyncEnumerable` of our own objects, such as a query of a database:

```csharp
// IAsyncEnumerable<Order> All()
new Get("/orders", orders.All())
```

The app reads the list anew at each request, and stops once the caller leaves. Each caller gets the same list, so a
route that depends on a `User` or an `id` takes a function.

A function is also the way for these cases:

| What we have | What we write |
| --- | --- |
| a list whose fields the [description](frontend.md#describe-the-routes-with-openapi) shall name | `orders.All` without the parentheses |
| a list of plain values, such as `IAsyncEnumerable<int>` | `numbers.All` |
| a `Task<Order[]>` or an array | `() => orders.All()` |

`orders.All()` alone shows as a list of anything in the description. In the last two cases it does not compile.

## An answer of our own

> **Ada:** As a user, I want each list of the shop as a file for my spreadsheet.\
> **Dev:** As a developer, I want to write such an answer once and use it at many routes.

Each verb takes an `IHttpAnswer` in place of a function. This one sends orders as CSV, a table in plain text:

```csharp
public sealed class CsvHttpAnswer(IAsyncEnumerable<Order> orders)
    : HttpAnswerEnvelope(
        new AsHttpAnswer(
            async (CancellationToken cancel) =>
                TypedResults.Text(
                    string.Join(
                        "\n",
                        await orders
                            .Select(order => $"{order.Id};{order.Item}")
                            .ToListAsync(cancel)
                    ),
                    "text/csv"
                ),
            // The description names the format.
            endpoint => endpoint.Produces<string>(200, "text/csv")
        )
    );
```

```csharp
new Get("/orders.csv", new CsvHttpAnswer(orders.All()))
```

The function takes the same parameters as the one of a route. The second function adds to the endpoint what the answer
needs, such as a filter. `HttpAnswerEnvelope` and `AsHttpAnswer` come from `AspDeck.Http`.

If an answer fails as the app starts, the message
[names the route](adr/0048-a-route-takes-its-answer-as-an-object.md). The compiler does not warn here of a record that a
`Get` cannot fill, and the app does not start with it.

## Missing and wrong values

An app has this [built in](adr/0009-an-app-has-protection-built-in.md). An enum joins our order:

```csharp
public enum Size { Small, Large }

public sealed record NewOrder(
    string Item,
    int Count,
    Size Size,
    // An order without a note is fine.
    string? Note = null
);
```

`{"item": null, "size": "Huge"}` gets 400, and the answer names each value at fault:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "item": ["The value is missing."],
    "count": ["The value is missing."],
    "size": ["The value cannot be read."]
  }
}
```

A value with a default, such as `Note`, may be missing. An enum is read and written by its name. The answer names a
hundred values at most.

If we want other rules, we add a `Json`. It starts from the strict ones and changes what we name:

```csharp
// We let null stand in for a text.
new Json(options => options.RespectNullableAnnotations = false)
```

.NET does not check what a list holds, so `["Green tea", null]` still reaches a route as a `string[]`. A result follows
the same rules: null in its `string` gets 500. JSON code made by the
compiler, a `JsonSerializerContext`, leaves out the check of a `struct`.

## Rules for a value

> **Ada:** As a user, I want to hear at once that nobody can order zero teas.\
> **Dev:** As a developer, I want such a rule beside the value it is about.

`AddValidation` of ASP.NET checks a body before our code runs. An ingredient turns it on, and the record names its rules:

```csharp
new AsIngredient(app => app.Services.AddValidation())
```

```csharp
// Without this mark no rule is checked.
[ValidatableType]
public sealed record NewOrder(string Item, [Range(1, 99)] int Count);
```

A function and a `JsonBody` then refuse `{"item": "Green tea", "count": 0}` with the same 400:

```json
{
  "title": "One or more validation errors occurred.",
  "errors": {
    "Count": ["The field Count must be between 1 and 99."]
  }
}
```

The method or use case does not run. `[Range]` comes from `System.ComponentModel.DataAnnotations`, and `[ValidatableType]`
from `Microsoft.Extensions.Validation`.

Without the mark the app starts, and every value passes. So does a marked record that is not `public`. ASP.NET finds
the records of `app.MapPost` by itself, and those of our routes by their mark alone.

The analyzer in AspDeck warns as we type, at a `JsonBody` and at a function, also for `[AsParameters]`:

```
DECK2: ASP.NET checks no rule in 'NewOrder'. Mark it with
[ValidatableType], as a public record or class, and call AddValidation.
```

It sees the mark alone. `AddValidation` is ours to call: without it, no rule of a marked record is checked either.

| What we have | What we do |
| --- | --- |
| a record inside a marked one, or in its `List<…>` or `IReadOnlyList<…>` | nothing, ASP.NET finds it |
| an array inside a marked record, such as `Item[]` | we take a `List<…>`, for the rules inside an array can stay unchecked without a warning |
| a record in a `Dictionary<…>`, or in a list of lists | we take a list of records, for the rules inside stay unchecked without a warning |
| a rule at a field, at the constructor of a class, or at a property that is not `public` | we put it at a `public` property |
| a record with a `TryParse` | we check it there, for ASP.NET passes over the rules of its values |
| an interface with `[JsonDerivedType]` as the body | we put it into a marked record |
| a record in a `[JsonDerivedType]` that is not `public` | we make it `public`, for its rules stay unchecked without a warning |
| a `record struct`, or a generic record such as `Page<Item>` | we put it into a marked record, for it cannot have the mark itself |
| a rule about several values | the record is an `IValidatableObject` |
| a marked record in another project | that project calls `AddValidation` itself, in an ingredient of its own |
| the build error `ASP0029` | .NET 10 calls the mark experimental, so the project adds `<NoWarn>$(NoWarn);ASP0029</NoWarn>` |
| a warning at a service with rules of its own | `[FromServices]` ahead of it ends it |
| a route without the check | `DisableValidation` on its endpoint or its group. `DECK2` looks at the record alone, and still warns without a mark |
| a rule for a number or a text in a function | `([Range(1, 9)] int shelf) => …` alone, for it needs no mark |
| a rule for a value of the path in `Taking` | a [value of our own](#a-value-or-an-answer-of-our-own) with `([FromRoute, Range(1, 9)] int shelf, HttpContext request) => …` |

A `JsonBody` differs from a function in three details:

| Case | `JsonBody` | Function |
| --- | --- | --- |
| an error speaks of the body itself, or of an item if it is a list | it says `body` or `body[1].Count` | it says the name of its parameter |
| a value ahead of the body cannot be read | the 400 leaves out the broken rules of the body | it names them |
| the endpoint has a filter of our own, also from an [`Intercepted`](middleware.md#a-ready-filter) | the filter runs, and the 400 is sent once `next` returns | the filter does not run |

[ADR 0051](adr/0051-aspnet-validates-a-json-body.md) has the reasons.

## Groups

> **Ada:** As a user, I want all my settings in one place.\
> **Dev:** As a developer, I want to write a shared path once.

```csharp
new Routes(
    new RouteGroup("/settings",
        // GET /settings/theme answers with a text.
        new Get("/theme", () => "dark"),
        // A group may hold further groups.
        new RouteGroup("/mail",
            // GET /settings/mail/sender answers with a text.
            new Get("/sender", () => "Ada")
        )
    ),
    new Get("/hello", () => "Hello!")
)
```

A `RouteGroup` is a route itself, so it works wherever a single route does. A value in its path, such as
`/orders/{id}`, reaches each route inside.

## Routes of ASP.NET

> **Ada:** As a user, I want nobody without a login to read the list of users.\
> **Dev:** As a developer, I want to keep routes I wrote for ASP.NET, and close them for sure.

`AsRoute` takes the calls of ASP.NET as they are. A `Closed` around it asks for the login on each route inside:

```csharp
new Closed(
    login,
    new AsRoute(
        _ => { },
        endpoints =>
        {
            var admin = endpoints.MapGroup("/admin");
            admin.MapGet("/users", () => "Ada");
        }
    )
)
```

Another ingredient may still change such a route or group, if it acts at `Place.Routes`. The order of the two ingredients
has no meaning:

```csharp
var groups = new List<RouteGroupBuilder>();
new WebApp(
    new Routes(
        new AsRoute(
            _ => { },
            endpoints =>
            {
                groups.Add(endpoints.MapGroup("/admin"));
                groups[0].MapGet("/users", () => "Ada");
            }
        )
    ),
    // GET /admin/users asks for the login of the app.
    new AsIngredient(Place.Routes, _ => groups[0].RequireAuthorization())
)
```

| What another ingredient adds | What happens |
| --- | --- |
| a `RequireAuthorization()` on a route, on a group or on `MapControllers()` | the routes ask for the login |
| a further route in a group | it has the path, the login and the access of the group |
| an `AllowAnonymous()` inside a `Closed` | the app [does not start](adr/0002-an-app-put-together-wrong-does-not-start.md) |
| an `AllowAnonymous()` inside an `Open` without a `Closed` | the routes are open for everyone, as with an `[AllowAnonymous]` |

Once the app starts, such as in a hosted service, a change of a group has no effect, and one of a single route throws.
[ADR 0054](adr/0054-an-app-builds-its-routes-last.md) has the reasons.

## A class for several routes

> **Ada:** As a user, I want orders to work alike in every app.\
> **Dev:** As a developer, I want to use a part of one app in the next one.

We give the part a name. `IOrders` is an interface of our own that finds the orders:

```csharp
public sealed record NoSuchOrder(Guid Id);

public interface IOrders
{
    Task<Order[]> All();
    Task<OneOf<Order, NoSuchOrder>> Search(Guid id);
}

public sealed class OrderRoutes(IOrders orders) : RouteEnvelope(
    new RouteGroup("/orders",
        new Get("/", () => orders.All()),
        new Get("/{id}")
            .Taking(new RouteValue<Guid>("id"))
            .Responding(orders.Search, new Ok200(), new NotFound404())
    )
);
```

An app then lists `new OrderRoutes(orders)` in its `Routes`, beside other routes or in a `Closed`. A part that is more
than routes wears an `IngredientEnvelope`.
