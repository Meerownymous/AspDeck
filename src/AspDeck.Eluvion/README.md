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
using System.Linq;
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
            new Get("/", new AllTodos(todos)),
            new Post("/",
                new TodoCreation(todos)
                    // 201 with the id, or 422 with the text.
                    .Taking(new JsonBody<TodoCreation.Wish>())
            )
        )
    )
).RunAsync();

// What the app stores. No use case gives it out.
public sealed record Todo(Guid Id, string Title);

public sealed class AllTodos(ConcurrentQueue<Todo> todos)
    : UseCaseEnvelope<AllTodos.ListedTodo[]>(start =>
        start.Craft(new TodosAsList(todos))
    )
{
    public sealed record ListedTodo(string Title);
}

public sealed class TodosAsList(ConcurrentQueue<Todo> todos)
    : CraftEnvelope<ValueTuple, AllTodos.ListedTodo[]>(_ =>
        todos
            .Select(todo => new AllTodos.ListedTodo(todo.Title))
            .ToArray()
    );

public sealed class TodoCreation(ConcurrentQueue<Todo> todos)
    : UseCaseEnvelope<
        TodoCreation.Wish,
        OneOf<Created<TodoCreation.SavedTodo>, Unacceptable>
    >(wish =>
        wish
            .VerifiedAgainst(new BlankTitle())
            .Craft(new WishAsTodo())
            .Effect(new InTodos(todos))
            .Craft(new TodoAsSaved())
    )
{
    public sealed record Wish(string Title);
    public sealed record SavedTodo(Guid Id);
}

// If the title is blank, the use case ends with an Unacceptable.
public sealed class BlankTitle()
    : CraftEnvelope<
        TodoCreation.Wish,
        IOptional<OneOf<Created<TodoCreation.SavedTodo>, Unacceptable>>
    >(
        new ConditionalCraft<
            TodoCreation.Wish,
            OneOf<Created<TodoCreation.SavedTodo>, Unacceptable>
        >(
            wish => string.IsNullOrWhiteSpace(wish.Title),
            _ => new Unacceptable("A todo needs a title.")
        )
    );

public sealed class WishAsTodo()
    : CraftEnvelope<TodoCreation.Wish, Todo>(wish =>
        new Todo(Guid.NewGuid(), wish.Title)
    );

public sealed class InTodos(ConcurrentQueue<Todo> todos)
    : EffectEnvelope<Todo>(todo => todos.Enqueue(todo));

public sealed class TodoAsSaved()
    : CraftEnvelope<
        Todo,
        OneOf<Created<TodoCreation.SavedTodo>, Unacceptable>
    >(todo =>
        new Created<TodoCreation.SavedTodo>(
            new TodoCreation.SavedTodo(todo.Id)
        )
    );
```

## Parts

| What you want | Code |
| --- | --- |
| a wish from the path | `new Get("/todos/{id}", new TodoSearch(todos).Taking(new RouteValue<Guid>("id")))` |
| a use case without a wish | `new Get("/health", new DatabaseCheck(database))` |
| a wish made from one value | `new TodoClosing(todos).Taking(new RouteValue<Guid>("id"), id => new(id))` |
| a wish made from the path and the body | `new TodoEditing(todos).Taking(new RouteValue<Guid>("id"), new JsonBody<TodoEditing.Wish.NewContent>(), (id, content) => new(id, content))` |
| a use case every night, with a setting | `new Cycle("old todos").DailyAt(new TimeOnly(3, 0), zone).Doing(new TodoDeletion(todos).Taking(() => new(settings.Value("Todos:Days", 365).Ranged(1, 3_650).Value())))` |
| a use case for each job, which makes the wish | `new Jobs<Mail>("mails", mails).Doing(new Sending(smtp).Taking((Mail mail) => new(mail.To, mail.Text)))` |
| a use case without a wish after each pause | `new Cycle("check", TimeSpan.FromMinutes(10)).Doing(new DatabaseCheck(database))` |
| 201 with the header `Location` | `.Responding(todo => TypedResults.Created($"/todos/{todo.Id}", todo))` |
| another answer to a refusal on one route | `.Responding(new Ok200(), new NotFound404())` |
| another answer to a refusal in the whole app | `new RefusalAnswers(new AnswerTo<NoSuch>(new NotFound404()))` |
| an answer to a refusal of your own | `new RefusalAnswers(new AnswerTo<SoldOut>(new ContentCaseAnswer(409)))` |
| another answer to a single outcome | `.Responding(new NoContent204())` |
| one answer for each outcome, in the same order | `.Responding(new Created201(), new Unprocessable422(), new Conflict409())` |
| a use case in a test | `await new TodoCreation(todos).Yield(new TodoCreation.Wish("Buy tea"))` |

`TodoSearch`, `TodoClosing`, `TodoEditing`, `TodoDeletion`, `Sending` and `DatabaseCheck` are use cases like `TodoCreation`.
Each of them has its wish as a nested record, and C# knows which one `new(…)` makes.

## Rules

- A use case gives out a record of its own, never the one you store. Otherwise a client gets each value that you add to it
  later.
- A use case takes one wish, or none as a `UseCaseEnvelope<TOutcome>`. Without a wish, hand it to the route or to
  `.Doing(…)` without `.Taking(…)`.
- In a `Cycle`, each run gets a new wish. The app also makes one when it starts, so an unusable setting stops the start.
- A use case returns a plain value or a `OneOf` with two to six outcomes. You can't use a `OneOfBase`.
- Without `.Responding(…)`, each outcome gets its usual answer. A plain value gets 200 as JSON.
  The table below shows the outcomes of Replycate, which AspDeck brings along.
- The body is the content of the outcome as JSON. In a refusal, a text is sent as it is. `Done` has no body.
- If a `OneOf` has two plain outcomes, such as a `SavedTodo` and a `SoldOut` that is no `IRefusal`, name the answers with
  `.Responding(…)`. Without it, the compiler reports `DECK1003_UnansweredRefusal`, and the app doesn't start.
- In `.Responding(…)`, you can leave out the answers to the refusals at the end of the `OneOf`.
- If an `IRefusal` of your own has no answer, the compiler reports the error `DECK1003_UnansweredRefusal`, and the app
  doesn't start. In an app of several projects, only the start tells you.
- If you list too few or too many answers, your code doesn't compile. If you mix up the order of two answers, it still
  compiles.
- `Ok200`, `Created201` and `Unprocessable422` send the outcome as JSON. `NoContent204`, `NotFound404` and `Conflict409`
  have no body.
- In a `Cycle`, `.Taking(…)` takes a function. The app calls it once, when it starts, and a wrong setting keeps the app from
  starting. If the use case returns an `IRefusal`, the cycle logs an error.
- In `Jobs`, `.Taking(…)` takes a function with the class of the job: `(Mail mail) => …`. If the use case returns an `IRefusal`,
  the job counts as failed and is tried again.
- If a value can't be read, the app returns 400, and the use case doesn't run.
- If you use a `JsonBody` in a `Get` or `Delete`, the compiler warns you with `DECK1001_UnfillableRecord`, and the app
  doesn't start.
- `.Taking`, `.Responding` and `.Doing` with a use case need `using AspDeck.Eluvion;`. The chain needs `using Eluvion.Seed;`, and `Yield` needs
  `using Eluvion.UseCase;`.
- If the user leaves the page, each step of the use case is told through its `CancellationToken`.

| Outcome | Usual answer |
| --- | --- |
| `Done`, `Created`, `Accepted` | 200, 201, 202 |
| `NoSuch`, `Expired` | 404, 410 |
| `Unacceptable`, `Forbidden` | 422, 403 |
| `Conflict`, `Incomplete` | 409 |
| `TooMany`, `Unavailable` | 429, 503 |

## Links

- [A todo app, built route by route](https://github.com/Meerownymous/AspDeck/blob/main/docs/todo-app.md)
- [Use cases](https://github.com/Meerownymous/AspDeck/blob/main/docs/use-cases.md)
- [Eluvion](https://github.com/Meerownymous/Eluvion)
- [Reference of all classes](https://github.com/Meerownymous/AspDeck/blob/main/docs/reference.md)
