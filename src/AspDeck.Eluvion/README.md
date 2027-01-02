# AspDeck.Eluvion

With AspDeck.Eluvion, a route of [AspDeck](https://www.nuget.org/packages/AspDeck) can answer a request with a use case
from [Eluvion](https://www.nuget.org/packages/Eluvion). Everything about HTTP is in the route, so the use case doesn't
need to know about it. The package needs .NET 10.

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
using Replycate;
using Eluvion.Seed;
using Eluvion.UseCase;
using Microsoft.Extensions.Hosting;
using OneOf;
using Tonga;

var todos = new ConcurrentQueue<Todo>();

await new WebApp(
    new Url("http://localhost:5001"),
    new Routes(
        new RouteGroup("/todos",
            new Get("/", () => todos.ToArray()),
            new Post("/",
                new TodoCreation(todos)
                    .Taking(new JsonBody<NewTodo>())
                    // 201 with the Todo. An Unacceptable gets a 422.
                    .Responding(new Created201())
            )
        )
    )
).RunAsync();

public sealed record NewTodo(string Title);
public sealed record Todo(Guid Id, string Title);

public sealed class TodoCreation(ConcurrentQueue<Todo> todos)
    : UseCaseEnvelope<NewTodo, OneOf<Todo, Unacceptable>>(wish =>
        wish
            .VerifiedAgainst(new BlankTitle())
            .Craft(new WishAsTodo())
            .Effect(new InTodos(todos))
            .Craft(new TodoAsOutcome())
    );

// If the title is blank, the use case ends with an Unacceptable.
public sealed class BlankTitle()
    : CraftEnvelope<NewTodo, IOptional<OneOf<Todo, Unacceptable>>>(
        new ConditionalCraft<NewTodo, OneOf<Todo, Unacceptable>>(
            wish => string.IsNullOrWhiteSpace(wish.Title),
            _ => new Unacceptable("A todo needs a title.")
        )
    );

public sealed class WishAsTodo()
    : CraftEnvelope<NewTodo, Todo>(wish =>
        new Todo(Guid.NewGuid(), wish.Title)
    );

public sealed class InTodos(ConcurrentQueue<Todo> todos)
    : EffectEnvelope<Todo>(todo => todos.Enqueue(todo));

public sealed class TodoAsOutcome()
    : CraftEnvelope<Todo, OneOf<Todo, Unacceptable>>(todo => todo);
```

## Parts

| What you want | Code |
| --- | --- |
| a wish from the path | `new Get("/todos/{id}", new TodoSearch(todos).Taking(new RouteValue<Guid>("id")).Responding(new Ok200()))` |
| a wish made from one value | `new TodoClosing(todos).Taking(new RouteValue<Guid>("id"), id => new TodoToClose(id))` |
| a wish made from the path and the body | `new TodoEditing(todos).Taking(new RouteValue<Guid>("id"), new JsonBody<NewTodo>(), (id, content) => new TodoEdit(id, content))` |
| 201 with the header `Location` | `.Responding(todo => TypedResults.Created($"/todos/{todo.Id}", todo))` |
| another answer to a refusal on one route | `.Responding(new Ok200(), new NotFound404())` |
| another answer to a refusal in the whole app | `new RefusalAnswers(new AnswerTo<NoSuch>(new NotFound404()))` |
| an answer to a refusal of your own | `new RefusalAnswers(new AnswerTo<SoldOut>(new ContentCaseAnswer(409)))` |
| a single outcome | `.Responding(new Ok200())` |
| one answer for each outcome, in the same order | `.Responding(new Created201(), new Unprocessable422(), new Conflict409())` |
| a use case in a test | `await new TodoCreation(todos).Yield(new NewTodo("Buy tea"))` |

`TodoSearch`, `TodoClosing` and `TodoEditing` are use cases like `TodoCreation`. `TodoToClose` and `TodoEdit` are
records.

## Rules

- A use case takes one wish. It returns a plain value or a `OneOf` with two to six outcomes. You can't use a
  `OneOfBase`.
- The refusals of Replycate, which Eluvion brings along, have a usual answer: 404 for `NoSuch`, 422 for `Unacceptable`,
  403 for `Forbidden`, and 409 for `Conflict` and `Incomplete`. The body is their content, a text as it is and everything else as JSON. They come last in the `OneOf`.
- If an `IRefusal` of your own has no answer, the compiler reports the error `DECK1003_UnansweredRefusal`, and the app
  doesn't start. In an app of several projects, only the start tells you.
- If you list too few or too many answers, your code doesn't compile. If you mix up the order of two answers, it still
  compiles.
- `Ok200`, `Created201` and `Unprocessable422` send the outcome as JSON. `NoContent204`, `NotFound404` and `Conflict409`
  have no body.
- If a value can't be read, the app returns 400, and the use case doesn't run.
- If you use a `JsonBody` in a `Get` or `Delete`, the compiler warns you with `DECK1001_UnfillableRecord`, and the app
  doesn't start.
- `.Taking` and `.Responding` need `using AspDeck.Eluvion;`. The chain needs `using Eluvion.Seed;`, and `Yield` needs
  `using Eluvion.UseCase;`.
- If the user leaves the page, each step of the use case is told through its `CancellationToken`.

## Links

- [A todo app, built route by route](https://github.com/Meerownymous/AspDeck/blob/main/docs/todo-app.md)
- [Use cases](https://github.com/Meerownymous/AspDeck/blob/main/docs/use-cases.md)
- [Eluvion](https://github.com/Meerownymous/Eluvion)
- [Reference of all classes](https://github.com/Meerownymous/AspDeck/blob/main/docs/reference.md)
