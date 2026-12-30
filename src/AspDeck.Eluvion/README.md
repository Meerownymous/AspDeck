# AspDeck.Eluvion

AspDeck.Eluvion answers a route of [AspDeck](https://www.nuget.org/packages/AspDeck) with a use case of
[Eluvion](https://www.nuget.org/packages/Eluvion). The route says everything about HTTP, and the use case nothing. It
needs .NET 10.

```bash
dotnet add package AspDeck.Eluvion
```

## A whole app

```csharp
using System;
using System.Collections.Concurrent;
using AspDeck;
using AspDeck.Eluvion;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Route;
using Eluvion.Craft;
using Eluvion.Effect;
using Eluvion.Seed;
using Eluvion.UseCase;
using Microsoft.Extensions.Hosting;
using OneOf;

var todos = new ConcurrentQueue<Todo>();

await new WebApp(
    new Url("http://localhost:5001"),
    new Routes(
        new Get("/todos", () => todos.ToArray()),
        new Post("/todos",
            new TodoCreation(todos)
                .Taking(new JsonBody<NewTodo>())
                // One answer for each outcome, in their order.
                .Responding(new Created201(), new Unprocessable422())
        )
    )
).RunAsync();

public sealed record NewTodo(string Title);
public sealed record Todo(Guid Id, string Title);
public sealed record RefusedTitle(string Title);

public sealed class TodoCreation(ConcurrentQueue<Todo> todos)
    : UseCaseEnvelope<NewTodo, OneOf<Todo, RefusedTitle>>(wish =>
        wish
            .VerifiedAgainst(new BlankTitle())
            .Craft(new WishAsTodo())
            .Effect(new InTodos(todos))
            .Craft(new TodoAsOutcome())
    );

// Where the condition holds, the use case ends with the refusal.
public sealed class BlankTitle()
    : CaseEnvelope<NewTodo, OneOf<Todo, RefusedTitle>>(
        wish => string.IsNullOrWhiteSpace(wish.Title),
        wish => new RefusedTitle(wish.Title)
    );

public sealed class WishAsTodo()
    : CraftEnvelope<NewTodo, Todo>(wish =>
        new Todo(Guid.NewGuid(), wish.Title)
    );

public sealed class InTodos(ConcurrentQueue<Todo> todos)
    : EffectEnvelope<Todo>(todo => todos.Enqueue(todo));

public sealed class TodoAsOutcome()
    : CraftEnvelope<Todo, OneOf<Todo, RefusedTitle>>(todo => todo);
```

## Parts

| Want | Code |
| --- | --- |
| a wish from the path | `new Get("/todos/{id}", new TodoSearch(todos).Taking(new RouteValue<Guid>("id")).Responding(new Ok200(), new NotFound404()))` |
| a wish made of one value | `new TodoClosing(todos).Taking(new RouteValue<Guid>("id"), id => new TodoToClose(id))` |
| a wish of path and body | `new TodoEditing(todos).Taking(new RouteValue<Guid>("id"), new JsonBody<NewTodo>(), (id, content) => new TodoEdit(id, content))` |
| 201 with the header `Location` | `.Responding(todo => TypedResults.Created($"/todos/{todo.Id}", todo), new Unprocessable422())` |
| a single outcome | `.Responding(new Ok200())` |
| a use case in a test | `await new TodoCreation(todos).Yield(new NewTodo("Buy tea"))` |

`TodoSearch`, `TodoClosing` and `TodoEditing` are use cases like `TodoCreation`. `TodoToClose` and `TodoEdit` are records.

## Rules

- A use case has one wish and gives a plain value or a `OneOf` of two to six outcomes. A `OneOfBase` does not fit.
- Too few or too many answers do not compile. Two answers in the wrong order do.
- `Ok200`, `Created201` and `Unprocessable422` send the outcome as JSON. `NoContent204`, `NotFound404` and
  `Conflict409` have no body.
- A value that cannot be read gets 400, and the use case does not run.
- A `Get` or `Delete` with a `JsonBody` does not start, and the compiler warns with `DECK1001_UnfillableRecord`.
- `.Taking` and `.Responding` need `using AspDeck.Eluvion;`. The chain needs `using Eluvion.Seed;`, and `Yield` needs
  `using Eluvion.UseCase;`.
- A use case takes no `CancellationToken`. It runs to its end, also if the caller leaves.

## Links

- [A todo app, built route by route](https://github.com/Meerownymous/AspDeck/blob/main/docs/todo-app.md)
- [Use cases](https://github.com/Meerownymous/AspDeck/blob/main/docs/use-cases.md)
- [Eluvion](https://github.com/Meerownymous/Eluvion)
- [Reference of all classes](https://github.com/Meerownymous/AspDeck/blob/main/docs/reference.md)
