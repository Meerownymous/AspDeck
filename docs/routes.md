# Routes

This page explains routes and the JSON they read in detail. The [README](../README.md#sending-data) shows the first ones.

## Values from the path

> **Ada:** As a user, I want to see one of my orders.\
> **Dev:** As a developer, I want my routes to say what they return, without any HTTP code.

```csharp
public sealed record Order(Guid Id, string Item);
```

```csharp
new Routes(
    // GET /orders/{id} returns the order as JSON.
    new Get("/orders/{id}",
        (Guid id) => new Order(id, "Green tea")
    )
)
```

The parameter `id` gets the value of `{id}` in the path. Your function can return its result directly or as a `Task`.

## Stop work nobody waits for

> **Ada:** As a user, I want to leave a slow page and open the next one.\
> **Dev:** As a developer, I want the database to stop reading when the user has left the page.

Add a `CancellationToken` to the parameters of your function. ASP.NET cancels it when the user leaves the page:

```csharp
new Get("/orders", (CancellationToken cancel) => orders.All(cancel))
```

Here `orders` passes the token on to the database. Your function can have other parameters too. If the read then throws
an `OperationCanceledException`, you won't see an error in the log.

## Values from the body

> **Ada:** As a user, I want to order something, change it and cancel it.\
> **Dev:** As a developer, I want to get what the user sends as an object of my own type.

The body of a request is the JSON that the client sends. We describe it with a record:

```csharp
public sealed record NewOrder(string Item);
```

```csharp
new Routes(
    new RouteGroup("/orders",
        // POST /orders reads {"item": "Green tea"} as a NewOrder.
        new Post("/",
            (NewOrder order) => new Order(Guid.NewGuid(), order.Item)
        ),
        // PUT /orders/{id} reads the id from the path
        // and the order from the body.
        new Put("/{id}",
            (Guid id, NewOrder order) => new Order(id, order.Item)
        ),
        // DELETE /orders/{id} only needs the id.
        new Delete("/{id}", (Guid id) => $"Cancelled {id}")
    )
)
```

The [`RouteGroup`](#groups) puts `/orders` in front of each path inside.

`Patch` works like `Put`. Use it to change a part of an order. If a function in a `Post`, `Put` or `Patch` has a record
as a parameter, the app fills it from the body.

`Get` and `Delete` read their values from the path or the query. If a record could only be filled from a body, the compiler
[warns you](adr/0011-an-app-brings-its-analyzer.md), and the app
[doesn't start](adr/0002-an-app-put-together-wrong-does-not-start.md). If your client really has to send a body there,
write `([FromBody] NewOrder order) => …`.

## An answer for each outcome

> **Ada:** As a user, I want to be told if this todo is already on my list.\
> **Dev:** As a developer, I want the build to fail if I forget an answer in a route.

If a route always answers 200, its function just returns the value and needs no HTTP code. If a method has several
outcomes, it returns a `OneOf`. That is a type for one of several possible values, and it comes with AspDeck. This way, the
method doesn't need to know about HTTP either. For an unexpected error, the method still throws an exception, and
[`OnError`](errors-and-logs.md) answers it.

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

In the route, you list the values it takes, the method, and one answer for each outcome. The answers have the same order as
the types in the `OneOf`:

```csharp
new Routes(
    new RouteGroup("/todos",
        // 201 with the Todo, or 409.
        new Post("/")
            .Taking(new JsonBody<NewTodo>())
            .Responding(
                todoRepo.Add, new Created201(), new Conflict409()
            ),
        // 200 with the Todo, or 404.
        new Put("/{id}")
            .Taking(new RouteValue<Guid>("id"), new JsonBody<NewTodo>())
            .Responding(todoRepo.Edit, new Ok200(), new NotFound404())
    )
)
```

The app checks the [rules of the record](#rules-for-a-value) in a `JsonBody`, just as it does for a function. If you use a
`JsonBody` in a `Get` or a `Delete`, the compiler warns you, and the app [doesn't start](#values-from-the-body).

If an answer is missing, or the parameters of the method don't match, your code doesn't compile. If a route has no method,
the app doesn't start. If the client sends a bad value, it gets the [same 400](#missing-and-wrong-values) as on every
other route, and the method doesn't run.

| What the route takes | How you write it |
| --- | --- |
| the JSON body | `new JsonBody<NewTodo>()`, once per route, in a `Post`, `Put` or `Patch` |
| a text that the client sends as Base64, with any content type. A body that isn't Base64 of UTF-8 gets a 400. | `new Base64Body()`, once per route, in a `Post`, `Put` or `Patch` |
| JSON in a text, such as a Base64 body. It gets the same 400 as a `JsonBody`. | `new JsonText<NewTodo>(new Base64Body())` |
| a value from the path, including the path of a `RouteGroup` | `new RouteValue<Guid>("id")`, for a `Guid`, a number, a date or a text |
| a [value from the query](#a-value-from-the-query) | `new QueryValue<int>("page", 1)`, with the same types as a `RouteValue` |
| an [enum in the path](#an-enum-in-the-path) | `new RouteEnum<OrderState>("state")` |
| the [`User`](logins.md#the-user) who is logged in | `new LoggedInUser()`, inside a `Closed` |
| a JSON body of at most 100,000 bytes. A larger one gets a [413](files.md#a-smaller-limit). | `new JsonBody<NewTodo>().SizeLimited(100_000)` |
| two to five of these | list them in the same order as the parameters of the method |
| nothing | `.Taking()` |

If a method takes many values, it's often clearer to put them into a record.

| Answer | What it sends |
| --- | --- |
| `Ok200`, `Created201`, `Unprocessable422` | 200, 201 or 422 with the value as JSON |
| `NoContent204`, `NotFound404`, `Conflict409`, `Unavailable503` | 204, 404, 409 or 503 without a body |

### A value from the query

`/orders/recent?days=30` returns the orders of the last 30 days, and `/orders/recent` those of the last seven:

```csharp
// Order[] Recent(int days)
new Get("/orders/recent")
    .Taking(new QueryValue<int>("days", 7).Ranged(1, 365))
    .Responding(orders.Recent, new Ok200())
```

The second value is the fallback for a request without `days`. If you leave it out, as in `new QueryValue<int>("days")`,
such a request gets a 400. So does one with a value that can't be read, such as `?days=tea`.

With `Ranged`, both limits are allowed. A number outside of them gets a 400 that names them:

```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "days": ["The field days must be between 1 and 365."]
  }
}
```

The [description](frontend.md#describe-the-routes-with-openapi) shows the fallback and the limits. If the fallback is
outside of them, the app doesn't start. A number from the path works the same way:
`new RouteValue<int>("shelf").Ranged(1, 9)`.

### An enum in the path

`/orders/Open` returns all open orders. A `RouteEnum` reads the state by its name:

```csharp
public enum OrderState { Open, Paid, Sent }
```

```csharp
// Order[] InState(OrderState state)
new Get("/orders/{state}")
    .Taking(new RouteEnum<OrderState>("state"))
    .Responding(orders.InState, new Ok200())
```

Your method only gets states that are defined in the enum. The
[description](frontend.md#describe-the-routes-with-openapi) lists them. A function `(OrderState state) => …` reads the same
names, also from a query, a header or a form:

| Path | Result |
| --- | --- |
| `/orders/Paid` | `Paid` |
| `/orders/paid`, `/orders/Lost` | 400 |
| `/orders/1`, `/orders/99` | 400 |
| `/orders/Open,Paid` | 400 |

If the enum has `[Flags]`, a function takes a list of names and a number too. A `RouteEnum` still only takes one name. A
`RouteValue` with an enum doesn't compile, and neither does a `RouteEnum` with any other type.

If you rename a state with `JsonStringEnumMemberName`, clients still have to use the C# name in the path, as they do with a
function. The description lists the C# name there.

### The address of a new todo

`Created201` doesn't send a `Location` header, because it doesn't know your paths. If you need one, write a function in its
place. The other answers stay as they are:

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

The function gets the first outcome and returns a typed result, such as
[a redirect or a file](#a-redirect-a-file-or-a-text-with-a-status). If you use `TypedResults.Json(todo)` or anything from
`Results`, the [description](frontend.md#describe-the-routes-with-openapi) leaves it out, because the types of these
results don't tell the status.

A method can have two to six outcomes, and only the first one can have a function. If your method has a single outcome, you
only write the function:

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

You can't use one function for a whole `OneOf`, because that doesn't compile. A method that returns nothing needs
[an answer](#a-method-that-returns-nothing), because there is no value to give to a function. `TypedResults` comes from
`Microsoft.AspNetCore.Http`.

### The usual answer to an outcome

AspDeck brings along the package [Replycate](https://github.com/Meerownymous/Replycate), which has the outcomes that most
apps need. If your function returns one, the route knows the answer:

```csharp
// OneOf<Order, NoSuch<Guid>> Search(Guid id)
// 200 with the order, or 404 with the id.
new Get("/orders/{id}", (Guid id) => orders.Search(id))
```

It doesn't matter if the function returns a `Task`. This table shows [every usual answer](use-cases.md#the-usual-answer-to-an-outcome),
and with `RefusalAnswers` you [change one for the whole app](use-cases.md#another-answer-for-the-whole-app). If an outcome
has no answer, the app doesn't start. A function with any other result answers as in ASP.NET.

### A method that returns nothing

If a method is `void` or returns a plain `Task`, give it one answer:

```csharp
// void Clear()
new Delete("/todos")
    .Taking()
    // 204 without a body.
    .Responding(todoRepo.Clear, new NoContent204())
```

The app sends the answer when the method is done. If the method throws, the client gets a 500.

The answer must not have a body. So you can also use `NotFound404`, `Conflict409` or
[your own answer](#your-own-value-or-answer) made from an `EmptyCaseAnswer`. If you use an answer with a body here,
such as `Ok200` or `Created201`, the app doesn't start. If you list two answers, your code doesn't compile.

### The method

The method returns its outcome or a `Task` of it, or [nothing](#a-method-that-returns-nothing). A plain value counts as a
single outcome: `.Responding(todoRepo.All, new Ok200())`. If the method returns a `Task`, its last parameter can be a
`CancellationToken`.

| The method | What you do |
| --- | --- |
| exists both with and without a token | Write a lambda, because C# can't choose between the two. |
| returns a `ValueTask`, so the app doesn't compile or doesn't start | Write a lambda: `() => todoRepo.Save().AsTask()` |
| is `async void` | Let it return a `Task`, because nobody can wait for an `async void`. |
| takes its values in another order | Write a lambda: `(id, todo) => todoRepo.Edit(todo, id)` |

### The namespaces

| Namespace | What you use from it |
| --- | --- |
| `AspDeck.Http` | `JsonBody`, `RouteValue`, `QueryValue`, `RouteEnum`, `LoggedInUser`, `Ok200`, `NotFound404` and the other answers |
| `Microsoft.AspNetCore.Mvc` | `FromHeader`, if you write your own value |
| `OneOf` | `OneOf` |

### Your own value or answer

With a `ParameterRequestValue`, you can take everything that a route function could take, such as a header:

```csharp
// "de" for a request with the header Accept-Language: de.
public sealed class Language()
    : RequestValueEnvelope<string>(
        new ParameterRequestValue<string>(keep =>
            (
                HttpContext request,
                [FromHeader(Name = "Accept-Language")]
                string language = "en"
            ) => keep(request, language)
        )
    );
```

`.Taking(new Language())` then passes the text to your method. If ASP.NET can't read the value, the client gets a 400, as it
does with a function.

You can also write your own answer and choose its status:

```csharp
public sealed class Gone() : CaseAnswerEnvelope(new EmptyCaseAnswer(410));
```

## A redirect, a file or a text with a status

> **Ada:** As a user, I want to download my invoice.\
> **Dev:** As a developer, I want to be able to send every answer that ASP.NET has.

If none of the [answers in AspDeck](#an-answer-for-each-outcome) fits, let your function return a typed result of ASP.NET.
You create it with `TypedResults`. If the function can return several kinds of results, list them in a `Results<…>` before
its parameters:

```csharp
new Routes(
    // Sends a 302 to the products.
    new Get("/teas", () => TypedResults.Redirect("/products")),
    // Sends the invoice as a file, or a 404 with a text.
    new Get("/invoices/{id}",
        Results<PhysicalFileHttpResult, ContentHttpResult> (Guid id) =>
            invoices.Has(id)
                ? TypedResults.PhysicalFile(invoices.Path(id))
                : TypedResults.Text("No such invoice.", statusCode: 404)
    )
)
```

`invoices` is our own object. `Results<…>` takes two to six results. If your function returns one that isn't in the list,
the build fails. For an `async` function, write `async Task<Results<…>> (Guid id) => …`. If only the first outcome needs
this, it's shorter to write a [function next to the other answers](#the-address-of-a-new-todo).

`Results<…>` and the result types come from `Microsoft.AspNetCore.Http.HttpResults`, and `TypedResults` comes from
`Microsoft.AspNetCore.Http`. For a redirect, a file or a text, the
[description](frontend.md#describe-the-routes-with-openapi) always says 200, even if the route sends another status.

## A list without a function

> **Ada:** As a user, I want to see the order that came in a second ago.\
> **Dev:** As a developer, I want to give my list to the route as it is.

You can give a `Get` an `IAsyncEnumerable` of your own objects, such as a database query:

```csharp
// IAsyncEnumerable<Order> All()
new Get("/orders", orders.All())
```

The app reads the list again for each request, and stops reading when the client disconnects. Every client gets the same
list. If the result depends on a `User` or an `id`, use a function.

You also need a function in these cases:

| What you have | What you write |
| --- | --- |
| a list whose fields you want to see in the [description](frontend.md#describe-the-routes-with-openapi) | `orders.All` without the parentheses |
| a list of plain values, such as `IAsyncEnumerable<int>` | `numbers.All` |
| a `Task<Order[]>` or an array | `() => orders.All()` |

If you write `orders.All()`, the description only says that the route returns a list, and doesn't say of what. In the last
two cases, a list without a function doesn't compile.

## Write your own answer

> **Ada:** As a user, I want to download each list in the shop as a file for my spreadsheet.\
> **Dev:** As a developer, I want to write such an answer once and use it in many routes.

`Get`, `Post` and the other verbs also take an `IHttpAnswer` in place of a function. This one sends orders as CSV, a table
in plain text:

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
            // The description says that this is CSV.
            endpoint => endpoint.Produces<string>(200, "text/csv")
        )
    );
```

```csharp
new Get("/orders.csv", new CsvHttpAnswer(orders.All()))
```

The first function can have the same parameters as a route function. In the second function, you add what the answer needs
to the endpoint, such as a filter. `HttpAnswerEnvelope` and `AsHttpAnswer` come from `AspDeck.Http`.

If an answer fails while the app starts, the message tells you which route it is. If your answer takes a record that a
`Get` can't fill, the app doesn't start. The compiler doesn't warn you about it here.

## Missing and wrong values

The app checks the JSON it reads, and this is [built in](adr/0009-an-app-has-protection-built-in.md). Let's add an enum to
our order:

```csharp
public enum Size { Small, Large }

public sealed record NewOrder(
    string Item,
    int Count,
    Size Size,
    // The client can leave out the note.
    string? Note = null
);
```

If a client sends `{"item": null, "size": "Huge"}`, it gets a 400, and the answer lists each wrong value:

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

If a value has a default, such as `Note`, the client can leave it out. The answer lists at most a
hundred values.

The check works the same way for a property that your constructor doesn't set:

```csharp
public sealed record NewOrder(string Item)
{
    // The client has to send a guest.
    public string Guest { get; init; }
    // A number is 0 if it is missing. With required, the client gets a 400.
    public required int Count { get; init; }
    public string Note { get; init; } = "";
}
```

`Guest` only appears in the answer if every other value of the order can be read.

Enums are read and written by their names. An enum takes exactly one name. Only an enum with `[Flags]` takes a list, such as
`"Read, Write"`.

If you want other rules, add `JsonRules`. They start with the strict rules, and each [feature](errors-and-logs.md#features)
changes one of them:

```csharp
new WebApp(
    new Url("http://localhost:5001"),
    // "small" instead of "Small", in requests and answers.
    new JsonRules(new CamelCaseEnums()),
    new Routes(new Post("/orders", orders.Add))
)
```

| Feature | What it changes |
| --- | --- |
| `CamelCaseEnums` | The app writes the names of enums in camelCase, and reads them in any case. A number still gets a 400. Outside of JSON, as in a [path](#an-enum-in-the-path), a query or a header, clients still have to use the C# name. |
| `UncheckedNulls` | `{"item": null}` reaches your route, although `Item` is a `string`. So does a [null in a list](#a-null-in-a-list). A missing value still gets a 400, except for a property like [`Guest`](#missing-and-wrong-values). An answer can contain such a null too, and no longer gets a 500. |

If you need another rule of `System.Text.Json`, write your own feature and pass it in the same way:

```csharp
public sealed class KebabCaseNames()
    : FeatureEnvelope<JsonSerializerOptions>(
        (options, _) =>
            options.PropertyNamingPolicy =
                JsonNamingPolicy.KebabCaseLower
    );
```

An app has one object `JsonRules` with all its features. If you add a second one, the app
[doesn't start](adr/0002-an-app-put-together-wrong-does-not-start.md). The features and `FeatureEnvelope` are in
`AspDeck.Feature`.

### A null in a list

A null in a list or a dictionary counts as a missing value. Here, an order has several teas:

```csharp
public sealed record TeaOrder(
    string[] Teas,
    // An item of this list may be null.
    string?[] Notes
);
```

If a client sends `{"teas": ["Green tea", null], "notes": [null]}`, it gets a 400 with the place in the list:

```json
{
  "errors": {
    "teas[1]": ["The value is missing."]
  }
}
```

It works the same way for a list inside a list, for a `JsonBody`, a `JsonText` and a function. In these cases, .NET doesn't
tell whether an item may be null:

| Where the list is | What the app does with a null in it |
| --- | --- |
| The list itself is the body, as in `JsonBody<string[]>`. | It sends a 400, even for a `string?[]`. A function still gets the null. |
| The list is a class of your own, such as `class Teas : List<string>`. | It lets the null through. |
| The item is a `T` without `where T : notnull`. | It lets the null through. |

### A null in an answer

The same rules apply to what you return: if a `string` in your result is null, the client gets a 500. The app doesn't check
the items of a list there. If you use a `JsonSerializerContext`, where the compiler generates the JSON code, a `struct`
isn't checked.

## Rules for a value

> **Ada:** As a user, I want to be told right away that I can't order zero teas.\
> **Dev:** As a developer, I want to write such a rule right next to the value.

You write the rules in the record, and the app checks them before your code runs. You don't have to do anything else:

```csharp
public sealed record NewOrder(string Item, [Range(1, 99)] int Count);
```

```csharp
new Post("/orders", (NewOrder order) => orders.Add(order))
```

If a client now sends `{"item": "Green tea", "count": 0}`, it gets a 400. This works the same way with a function, a
`JsonBody` and a route from `app.MapPost`:

```json
{
  "title": "One or more validation errors occurred.",
  "errors": {
    "Count": ["The field Count must be between 1 and 99."]
  }
}
```

`[Range]` comes from `System.ComponentModel.DataAnnotations`, and so do `[Required]`, `[MaxLength]` and `[EmailAddress]`.
The app also checks records inside a record or a list. The answer then says `Items[1].Count`, or `Items[0].Value.Count`
for a dictionary.

| What you want | What you do |
| --- | --- |
| a rule about several values | Let the record implement `IValidatableObject`. |
| a rule for a number or a text in a function | `([Range(1, 9)] int shelf) => …` |
| limits for a number from the path or the query in `Taking` | `new RouteValue<int>("shelf").Ranged(1, 9)` |
| another rule for a value in `Taking` | Write [your own value](#your-own-value-or-answer) with `([FromQuery, MaxLength(20)] string word, HttpContext request) => …` |
| a route without the check | Call `DisableValidation` on its endpoint or its group. |
| a value or record without the check | Add `[SkipValidation]` from `Microsoft.Extensions.Validation`. In .NET 10, it needs `<NoWarn>$(NoWarn);ASP0029</NoWarn>`. |
| to use AspDeck in an app that already calls `AddValidation` | Remove the call, or keep it. If you keep it, its options and resolvers still work. |

A rule has to fit the type of its value. If you put `[MaxLength]` on an enum, or `[StringLength]` on a `Guid`, the app
refuses every request.

The app doesn't check these rules:

| Where the rule is | What you do |
| --- | --- |
| on a field, or on a property that is not `public` | Put it on a `public` property. |
| on a property that has the same name as one in the base class, but another type | Rename the property. |
| inside a value that a property computes | Give the property itself a rule, such as `[Required]`. |
| in a record that is also a service of the app, or in a `JsonBody<IEnumerable<…>>` | Use a separate record for the request, or a list. |
| in a type with a `BindAsync` | Check the value in `BindAsync`. |
| in a record inside a `Tuple`, or in a class that `[MetadataType]` points to | Use a record, and put the rule on its property. |
| on a property with `[JsonIgnore]`, even in an `[AsParameters]` record | Remove the `[JsonIgnore]`. |
| in a derived record without a `[JsonDerivedType]` | Add a `[JsonDerivedType]` for it. |

A `JsonBody` differs from a function in three details:

| Case | `JsonBody` | Function |
| --- | --- | --- |
| the error is about the body itself, or about an item if the body is a list | The answer says `body` or `body[1].Count`. | The answer says the name of the parameter. |
| a value before the body can't be read | The 400 doesn't list the broken rules of the body. | The 400 lists them. |
| the endpoint has your own filter, for example from an [`Intercepted`](middleware.md#a-ready-filter) | The filter runs, and the app sends the 400 after `next` returns. | The filter doesn't run. |

[ADR 0055](adr/0055-an-app-checks-every-rule.md) explains the reasons.

## Groups

> **Ada:** As a user, I want all my settings in one place.\
> **Dev:** As a developer, I want to write a shared path only once.

```csharp
new Routes(
    new RouteGroup("/settings",
        // GET /settings/theme returns a text.
        new Get("/theme", () => "dark"),
        // A group can contain other groups.
        new RouteGroup("/mail",
            // GET /settings/mail/sender returns a text.
            new Get("/sender", () => "Ada")
        )
    ),
    new Get("/hello", () => "Hello!")
)
```

A `RouteGroup` is a route too, so you can use it wherever you can use a single route. If its path contains a value, such as
`/orders/{id}`, every route inside can use it.

If two routes begin with the same part and no group holds them, [`DECK2002_ScatteredRoutes`](rules/DECK2002_ScatteredRoutes.md)
of the package [AspDeck.Snippers](../src/AspDeck.Snippers/README.md) reports it in the build.

## Routes of ASP.NET

> **Ada:** As a user, I don't want anybody to read the list of users without a login.\
> **Dev:** As a developer, I want to keep the routes I wrote for ASP.NET, and be sure that they need a login.

In an `AsRoute`, you can keep your ASP.NET calls as they are. If you put a `Closed` around it, every route inside needs the
login:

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

Another ingredient can still change such a route or group if it acts at `Place.Routes`. It doesn't matter which of the two
ingredients comes first in the list:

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
    // GET /admin/users now needs the login of the app.
    new AsIngredient(Place.Routes, _ => groups[0].RequireAuthorization())
)
```

| What another ingredient adds | What happens |
| --- | --- |
| a `RequireAuthorization()` on a route, on a group or on `MapControllers()` | The routes need the login. |
| another route in a group | It gets the path, the login and the access rules of the group. |
| an `AllowAnonymous()` inside a `Closed` | The app [doesn't start](adr/0002-an-app-put-together-wrong-does-not-start.md). |
| an `AllowAnonymous()` inside an `Open` without a `Closed` | The routes are open to everyone, as with an `[AllowAnonymous]`. |

These changes have to happen before the app starts. If you change a group later, for example in a hosted service, nothing
happens. If you change a single route later, you get an exception.
[ADR 0054](adr/0054-an-app-builds-its-routes-last.md) explains the reasons.
