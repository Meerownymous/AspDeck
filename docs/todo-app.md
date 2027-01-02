# A todo app

On this page we build a small todo app, route by route. Each request is answered by a use case. A use case is an object
for one thing that a user wants to do, and it knows nothing about HTTP. The routes come from AspDeck, and the use cases
come from [Eluvion](https://github.com/Meerownymous/Eluvion). The package `AspDeck.Eluvion` connects the two.

```csharp
new Post("/todos",
    new TodoCreation(todos)
        .Taking(new JsonBody<TodoCreation.Wish>())
)
```

You can read this route like a sentence. It creates a todo from the JSON body, and the app answers with 201. Each new
route adds one more sentence, so even an app with many routes is easy to read.

```bash
dotnet add package AspDeck.Eluvion
```

You find the whole code in [examples](../examples), in the folders that begin with `Todos`. To start the app, run this
in the folder of the repo:

```bash
dotnet run --project examples/Todos
```

## The app begins without a route

> **Ada:** As a user, I want to open my todos in the browser.\
> **Dev:** As a developer, I want one file that shows what the app can do.

`Program.cs` starts the app. For now, the app has an address and an empty list of routes:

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

In each of the next four steps, we add one route inside the parentheses of `Routes`, with a comma between the routes. At
the end you see [the whole file](#the-app-reads-as-a-list).

`RamTodos` keeps the todos in memory, so they are gone after a restart. If you want a database, write another class that
implements our interface `ITodos`, and change the line `var todos = new RamTodos();`.

## A list is a route

> **Ada:** As a user, I want to see what is left to do.\
> **Dev:** As a developer, I want to change what I store without changing what my users get.

We store a todo as a record:

```csharp
public sealed record Todo(Guid Id, string Title, bool Done);
```

This record never leaves our use cases. If it did, every user would also get each value that we add to it later. So our
first use case has a record of its own for what the list shows:

```csharp
public sealed class AllTodos(ITodos todos)
    : UseCaseEnvelope<AllTodos.ListedTodo[]>(start =>
        start
            .Craft(new SavedTodos(todos))
            .Craft(new TodosAsList())
    )
{
    public sealed record ListedTodo(Guid Id, string Title, bool Done);
}
```

It has two steps, and each one is a small class. `SavedTodos` reads the todos from the `ITodos`, and `TodosAsList` makes a
`ListedTodo` of each one. The route runs them again for each request and sends the result as JSON:

```csharp
new Get("/todos", new AllTodos(todos))
```

```bash
$ curl http://localhost:5001/todos
[]
```

## A todo opens by its id

> **Ada:** As a user, I want to open one todo, and I want to be told if it no longer exists.\
> **Dev:** As a developer, I want to keep everything about HTTP in the route.

The list needs no input from the user. This use case takes the id, and it has two possible outcomes: a `ShownTodo`, or a
`NoSuch`, which is one of the refusals of the package
[Replycate](https://github.com/Meerownymous/Replycate):

```csharp
public sealed class TodoSearch(ITodos todos)
    : UseCaseEnvelope<
        Guid,
        OneOf<TodoSearch.ShownTodo, NoSuch<Guid>>
    >(id =>
        id
            .Craft(new FoundTodo(todos))
            .Craft(new TodoAsShown())
    )
{
    public sealed record ShownTodo(string Title, bool Done);
}
```

`FoundTodo` looks up the todo in the `ITodos`, and `TodoAsShown` makes a `ShownTodo` of it. It has no id, because the user
already has it. The route only says where the id comes from:

```csharp
new Get("/todos/{id}",
    new TodoSearch(todos)
        .Taking(new RouteValue<Guid>("id"))
)
```

| Request | Answer |
| --- | --- |
| the id of an existing todo | 200 with its title, and whether it is done |
| an id that no todo has | 404 with the id |
| `/todos/tea`, where `tea` isn't an id | 400, and the use case doesn't run |

The route names no answer, because each outcome has a [usual one](use-cases.md#the-usual-answer-to-an-outcome): 200 for a
`ShownTodo`, 404 for a `NoSuch`. For a second good outcome, the app doesn't compile until the route names the answers.

## A new todo passes a chain of steps

> **Ada:** As a user, I don't want empty lines in my list.\
> **Dev:** As a developer, I want to read what happens to a new todo from top to bottom.

This use case has several steps, which run from top to bottom:

```csharp
public sealed class TodoCreation(ITodos todos)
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
```

The `Wish` is what the user sends, and the `SavedTodo` is what they get. Both are in the use case, so you see at a glance
what goes in and what comes out. If the title is blank, the first step ends the chain with an `Unacceptable`, and nothing is saved:

```csharp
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
```

The last step puts the id of the todo into a `Created`, so the app answers with 201 instead of 200:

```csharp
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

The route takes the wish from the JSON body:

```csharp
new Post("/todos",
    new TodoCreation(todos)
        .Taking(new JsonBody<TodoCreation.Wish>())
)
```

```bash
$ curl http://localhost:5001/todos --json '{"title": "Buy tea"}'
{"id":"0b6f…"}
```

| Body | Answer |
| --- | --- |
| `{"title": "Buy tea"}` | 201 with the id of the new todo |
| `{"title": " "}` | 422 with the text `A todo needs a title.` |
| `{}` | 400 with the name of the missing value, and the use case doesn't run |

## A todo is done, even after two clicks

> **Ada:** As a user, if I click twice by mistake, I still want to see my todo as done.\
> **Dev:** As a developer, I want to return the same answer if a request comes in twice.

The app only needs the id here, so the request has no body:

```csharp
new Post("/todos/{id}/done",
    new TodoCompletion(todos)
        .Taking(new RouteValue<Guid>("id"))
)
```

The outcome is a `Done` or a `NoSuch`. The first request returns a 200 without a body, and so does every later one. The
`ITodos` finds and changes the todo in a single step, so two requests at the same moment don't get in each other's way.

## The app reads as a list

> **Ada:** As a user, if the app gives a wrong answer, I want it fixed on the same day.\
> **Dev:** As a developer, I want to see each path with its answers in one place.

This is the whole `Program.cs`, without its `using` lines. Every path begins with `/todos`, so the routes are in one
`RouteGroup`, and each of them only has the rest of its path. If you need a fifth route, you add one more entry:

```csharp
var todos = new RamTodos();

await new WebApp(
    new Url("http://localhost:5001"),
    new Routes(
        new RouteGroup("/todos",
            new Get("/", new AllTodos(todos)),
            new Get("/{id}",
                new TodoSearch(todos)
                    .Taking(new RouteValue<Guid>("id"))
            ),
            new Post("/",
                new TodoCreation(todos)
                    .Taking(new JsonBody<TodoCreation.Wish>())
            ),
            new Post("/{id}/done",
                new TodoCompletion(todos)
                    .Taking(new RouteValue<Guid>("id"))
            )
        )
    )
).RunAsync();
```

## The use cases know nothing about HTTP

> **Ada:** As a user, I want the rules for my todos to still work in every new version.\
> **Dev:** As a developer, I want to test a rule without a server.

The use cases are in a separate project, `Todos.UseCases`. It references Eluvion and `OneOf`, but it doesn't know
AspDeck or ASP.NET. If somebody uses a route or an answer there, the build fails.

The project also has the package `Eluvion.Snippers.Harsh`. With this line in the `.editorconfig`, the build fails too if a
use case gives out a `Todo`:

```ini
[examples/Todos.UseCases/**.cs]
eluvion.stored_types = Todo
```

In a test, you run a use case with `Yield`:

```csharp
[Fact]
public async Task RefusesBlankTitleWithoutServer() =>
    Assert.Equal(
        new Unacceptable("A todo needs a title."),
        await new TodoCreation(new RamTodos())
            .Yield(new TodoCreation.Wish(" "))
    );
```

## A test starts the whole app

> **Ada:** As a user, I want an app that still works after each change.\
> **Dev:** As a developer, I want my tests to call the same routes as a user.

`WebApplicationFactory` from ASP.NET starts our `Program.cs` in memory, without a port:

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

The test project references the project `Todos` and the package `Microsoft.AspNetCore.Mvc.Testing`. Each test creates
its own factory and gets its own app, so no test sees the todos of another one.

---

## More to read

| Page | What you find there |
| --- | --- |
| [Use cases](use-cases.md) | more outcomes, how to send the address of a new object, a wish made from the path and the body |
| [Eluvion](https://github.com/Meerownymous/Eluvion) | all kinds of steps |
| [Tests](tests.md) | more about running the app in memory, and how to test with a logged-in user |
| [Decision 0057](adr/0057-a-common-outcome-has-a-usual-answer.md) | why each outcome has a usual answer |
