# AspDeck.Eluvion

This package answers a request with a use case. A use case is one thing a user wants of the app, as an object that knows
nothing about HTTP. [AspDeck](https://github.com/Meerownymous/AspDeck) brings the routes, and
[Eluvion](https://github.com/Meerownymous/Eluvion) brings the use cases.

```csharp
new Post("/todos",
    new TodoCreation(todos)
        .Taking(new JsonBody<NewTodo>())
        .Responding(new Created201(), new Unprocessable422())
)
```

We read a route as one sentence. It creates a todo from the JSON body, and answers 201, or 422 if the title is refused.
A new route is one more such sentence, so an app of many routes still reads as a list.

```bash
dotnet add package AspDeck.Eluvion
```

The package comes with version 0.7.0. Until then we
[take the code from GitHub](https://github.com/Meerownymous/AspDeck#starting-from-scratch).

On this page we build a small todo app. Its whole code is in
[examples](https://github.com/Meerownymous/AspDeck/tree/main/examples), in the folders that begin with `Todos`. We start
it from the folder of the repo:

```bash
dotnet run --project examples/Todos
```

## The app begins without a route

> **Ada:** As a user, I want to open my todos in the browser.\
> **Dev:** As a developer, I want one file that shows what the app can do.

`Program.cs` starts the app. It has an address and a place for its routes:

```csharp
using AspDeck;
using AspDeck.Eluvion;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Route;
using Todos;
using Todos.UseCases;

var todos = new RamTodos();

await new WebApp(
    new Url("http://localhost:5001"),
    new Routes()
).RunAsync();
```

Each of the next four steps puts one more route into the parentheses of `Routes`, with a comma between two routes. We
see the file [whole](#the-app-reads-as-a-list) at the end.

`RamTodos` keeps the todos in memory, so they are gone after a restart. For a database we write another class for our
interface `ITodos`, and change the line `var todos = new RamTodos();`.

## A list is a route

> **Ada:** As a user, I want to see what is left to do.\
> **Dev:** As a developer, I want to call my storage in the route, in one line.

A todo is a record:

```csharp
public sealed record Todo(Guid Id, string Title, bool Done);
```

`todos.All()` gives every todo. The route calls it anew for each request, waits for it and sends the todos as JSON:

```csharp
new Get("/todos", () => todos.All())
```

```bash
$ curl http://localhost:5001/todos
[]
```

## A todo opens by its id

> **Ada:** As a user, I want to open one todo, and to hear if it is gone.\
> **Dev:** As a developer, I want everything about HTTP in the route.

A list needs nothing from the user, so a function was enough. Here we write our first use case. It takes
the id and has two outcomes, the `Todo` or a `NoSuchTodo`:

```csharp
public sealed class TodoSearch(ITodos todos)
    : UseCaseEnvelope<Guid, OneOf<Todo, NoSuchTodo>>(id =>
        id.Craft(new FoundTodo(todos))
    );
```

`FoundTodo` is its one step, a small class that asks the `ITodos`. The route says where the id comes from, and names an
answer for each outcome in their order:

```csharp
new Get("/todos/{id}",
    new TodoSearch(todos)
        .Taking(new RouteValue<Guid>("id"))
        .Responding(new Ok200(), new NotFound404())
)
```

| Request | Answer |
| --- | --- |
| the id of a todo | 200 with the todo |
| the id of no todo | 404 |
| `/todos/tea`, which is no id | 400, and the use case does not run |

If we forget the `NotFound404`, the app does not compile.

## A new todo passes a chain of steps

> **Ada:** As a user, I want no empty lines in my list.\
> **Dev:** As a developer, I want to read what happens to a new todo from top to bottom.

This use case has several steps, one below the other:

```csharp
public sealed class TodoCreation(ITodos todos)
    : UseCaseEnvelope<NewTodo, OneOf<Todo, RefusedTitle>>(wish =>
        wish
            .VerifiedAgainst(new BlankTitle())
            .Craft(new WishAsTodo())
            .Effect(new InTodos(todos))
            .Craft(new TodoAsOutcome())
    );
```

The wish is what the user sends, a `NewTodo` with a title. If the title is blank, the first step ends the chain with a
`RefusedTitle`, and nothing is saved:

```csharp
public sealed class BlankTitle()
    : CaseEnvelope<NewTodo, OneOf<Todo, RefusedTitle>>(
        wish => string.IsNullOrWhiteSpace(wish.Title),
        wish => new RefusedTitle(wish.Title)
    );
```

The route takes the wish from the JSON body:

```csharp
new Post("/todos",
    new TodoCreation(todos)
        .Taking(new JsonBody<NewTodo>())
        .Responding(new Created201(), new Unprocessable422())
)
```

```bash
$ curl http://localhost:5001/todos --json '{"title": "Buy tea"}'
{"id":"0b6f…","title":"Buy tea","done":false}
```

| Body | Answer |
| --- | --- |
| `{"title": "Buy tea"}` | 201 with the new todo |
| `{"title": " "}` | 422 with the refused title |
| `{}` | 400 with the name of the missing value, and the use case does not run |

## A todo is done, also after two clicks

> **Ada:** As a user, I want to click twice by mistake and still see my todo as done.\
> **Dev:** As a developer, I want the same answer to a request that comes twice.

The id says it all here, so the request has no body:

```csharp
new Post("/todos/{id}/done",
    new TodoCompletion(todos)
        .Taking(new RouteValue<Guid>("id"))
        .Responding(new Ok200(), new NotFound404())
)
```

The first request and each later one get a 200 with the todo, done. The `ITodos` finds and changes the todo in one step,
so two requests at the same moment do not get in each other's way.

## The app reads as a list

> **Ada:** As a user, I want a wrong answer fixed on the same day.\
> **Dev:** As a developer, I want to see each path with its answers in one place.

This is all of `Program.cs` below its `using` lines, and a fifth route is one more entry:

```csharp
var todos = new RamTodos();

await new WebApp(
    new Url("http://localhost:5001"),
    new Routes(
        new Get("/todos", () => todos.All()),
        new Get("/todos/{id}",
            new TodoSearch(todos)
                .Taking(new RouteValue<Guid>("id"))
                .Responding(new Ok200(), new NotFound404())
        ),
        new Post("/todos",
            new TodoCreation(todos)
                .Taking(new JsonBody<NewTodo>())
                .Responding(new Created201(), new Unprocessable422())
        ),
        new Post("/todos/{id}/done",
            new TodoCompletion(todos)
                .Taking(new RouteValue<Guid>("id"))
                .Responding(new Ok200(), new NotFound404())
        )
    )
).RunAsync();
```

## The use cases know no HTTP

> **Ada:** As a user, I want the rules for my todos to hold in each new version.\
> **Dev:** As a developer, I want to test a rule without a server.

The use cases are in a project of their own, `Todos.UseCases`. It has Eluvion and `OneOf`, but no AspDeck and no ASP.NET.
If somebody uses a route or an answer there, the build fails.

A test runs a use case with `Yield`:

```csharp
[Fact]
public async Task RefusesBlankTitleWithoutServer() =>
    Assert.Equal(
        new RefusedTitle(" "),
        await new TodoCreation(new RamTodos())
            .Yield(new NewTodo(" "))
    );
```

## A test starts the whole app

> **Ada:** As a user, I want an app that still works after each change.\
> **Dev:** As a developer, I want a test to ask the same routes as a user.

`WebApplicationFactory` of ASP.NET starts our `Program.cs` in memory, without a port:

```csharp
using Microsoft.AspNetCore.Mvc.Testing;

[Fact]
public async Task BeginsWithoutTodo()
{
    await using var app = new WebApplicationFactory<Program>();
    using var client = app.CreateClient();

    Assert.Equal(
        "[]",
        await client.GetStringAsync("/todos")
    );
}
```

The test project references the project `Todos` and the package `Microsoft.AspNetCore.Mvc.Testing`. Each test makes a
factory and so an app of its own, and no test sees the todos of another one.

---

## More to read

| Page | What you find there |
| --- | --- |
| [Use cases](https://github.com/Meerownymous/AspDeck/blob/main/docs/use-cases.md) | more outcomes, the address of a new object, a wish of a path and a body |
| [Eluvion](https://github.com/Meerownymous/Eluvion) | every kind of step |
| [Tests](https://github.com/Meerownymous/AspDeck/blob/main/docs/tests.md) | more about an app in memory, and a test with a logged-in user |
| [Decision 0050](https://github.com/Meerownymous/AspDeck/blob/main/docs/adr/0050-a-package-answers-with-a-use-case.md) | why the package works this way |
