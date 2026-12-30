# AspDeck

AspDeck composes an ASP.NET Core web app from objects: a `WebApp` takes ingredients, and `Routes` is one of them.
It needs .NET 10.

```bash
dotnet new web -n TodoApp
cd TodoApp
dotnet add package AspDeck
```

## A whole app

This is all of `Program.cs`:

```csharp
using System;
using System.Collections.Concurrent;
using System.Linq;
using AspDeck;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Login;
using AspDeck.Route;
using AspDeck.Setting;
using Microsoft.Extensions.Hosting;
using OneOf;

var settings = new AppSettings();
var todos = new RamTodos();

await new WebApp(
    new Url("http://localhost:5001"),
    new Routes(
        // The function returns the value: 200 with JSON.
        new Get("/todos", () => todos.All()),
        // One answer for each outcome, in the order of the OneOf.
        new Get("/todos/{id}")
            .Taking(new RouteValue<Guid>("id"))
            .Responding(todos.Search, new Ok200(), new NotFound404()),
        // Only a caller with the login reaches the routes inside.
        new Closed(
            new BasicAuthLogin(settings.Section("Login")),
            new Post("/todos")
                .Taking(new JsonBody<NewTodo>())
                .Responding(todos.Add, new Created201())
        )
    )
).RunAsync();

public sealed record NewTodo(string Title);
public sealed record Todo(Guid Id, string Title);
public sealed record NoSuchTodo(Guid Id);

public sealed class RamTodos
{
    private readonly ConcurrentQueue<Todo> todos = new();

    public Todo[] All() => todos.ToArray();

    public OneOf<Todo, NoSuchTodo> Search(Guid id) =>
        todos.FirstOrDefault(todo => todo.Id == id) is { } found
            ? found
            : new NoSuchTodo(id);

    public Todo Add(NewTodo wish)
    {
        var added = new Todo(Guid.NewGuid(), wish.Title);
        todos.Enqueue(added);
        return added;
    }
}
```

```bash
Login__ClientId=ada Login__Secret=green-tea dotnet run
curl -u ada:green-tea http://localhost:5001/todos \
    --json '{"title": "Buy tea"}'
```

## Parts

Lower-case names such as `todos`, `team` or `smtp` are objects of your own.

| Ingredient of a `WebApp` | Code |
| --- | --- |
| address, one or several | `new Url("http://localhost:5001")` |
| routes | `new Routes(new Get("/hello", () => "Hello!"))` |
| files of `wwwroot`, open to everyone | `new StaticFiles()` |
| `index.html` for paths without a route | `new FallbackPage().Except("/api")` |
| redirect to HTTPS, and HSTS | `new Https()` |
| proxy whose forwarded headers count | `new ReverseProxy("10.0.0.4")` |
| health check, `/health` without a path | `new Health("/ready").Check("database", cancel => database.Answers(cancel))` |
| answer to an exception, in place of a 500 | `new OnError(exception => Results.Text("Try again.", statusCode: 503))` |
| work at the start, and again after each pause | `new Cycle("cleanup", TimeSpan.FromMinutes(10), cancel => todos.CleanUp(cancel))` |
| stored jobs, asked for every 5 s, 14 tries each | `new Jobs<Mail>("mails", mails, (mail, cancel) => smtp.Send(mail, cancel))` |
| websites that may call the app (CORS) | `new AllowedOrigins("https://www.shop.example")` |
| limit per user or IP address | `new RequestLimit(100, TimeSpan.FromMinutes(1))` |
| roles of your own data, beside those of the login | `new Roles((user, cancel) => team.Roles(user.Id, cancel))` |
| service of ASP.NET | `new AsIngredient(builder => builder.Services.AddHttpClient())` |
| middleware | `new AsIngredient(Place.BeforeRoute, app => app.UseRequestTimeouts())` |

| Route | Code |
| --- | --- |
| function with values of path and query | `new Get("/todos/{id}/tags", (Guid id, int page = 1) => todos.Tags(id, page))` |
| function with a JSON body | `new Put("/todos/{id}", (Guid id, NewTodo wish) => todos.Edit(id, wish))` |
| logged-in user, inside a `Closed` | `new Get("/me", (User user) => user.Name)` |
| method that returns nothing | `new Delete("/todos").Taking().Responding(todos.Clear, new NoContent204())` |
| 201 with the header `Location` | `new Post("/todos").Taking(new JsonBody<NewTodo>()).Responding(todos.Create, todo => TypedResults.Created($"/todos/{todo.Id}", todo))` |
| shared path | `new RouteGroup("/admin", new Get("/users", () => team.Users()))` |
| role, inside a `Closed` | `new Open(new RoleAccess("admin"), new Delete("/todos/{id}", (Guid id) => todos.Remove(id)))` |
| open route inside a `Closed` | `new Open(new EveryoneAccess(), new Get("/help", () => "Ask us"))` |
| limit of its own | `new Get("/report", () => todos.Report()).Limited(10, TimeSpan.FromMinutes(1))` |
| several clients, each with a secret | `new Closed(new JoinedLogin(new BasicAuthLogin(settings.Section("Shop")), new BasicAuthLogin(settings.Section("Admin"))), new Get("/me", (User user) => user.Name))` |
| class of your own for some routes | `public sealed class TodoRoutes(RamTodos todos) : RouteEnvelope(new Get("/todos", () => todos.All()));` |

`Closed`, `Open`, `RouteGroup` and `Limited` take one route or several.

| For `.Taking(…)` and `.Responding(…)` | Classes |
| --- | --- |
| up to five values, in the order of the method's parameters | `RouteValue<T>`, `RouteEnum<T>`, `JsonBody<T>`, `LoggedInUser` |
| answers with the outcome as JSON | `Ok200`, `Created201`, `Unprocessable422` |
| answers without a body | `NoContent204`, `NotFound404`, `Conflict409` |

The method in `.Responding(…)` may return a `Task`, and take a `CancellationToken` as its last parameter.

`Jobs` need an `IBacklog<TJob>` of yours. Its methods, each with a last parameter `CancellationToken cancel = default`:

- `Task<IReadOnlyList<DueJob<TJob>>> DueJobs()`: jobs to do now, each a `new DueJob<TJob>(job, failedTries)`
- `Task End(TJob job)`: done, never due again
- `Task Postpone(TJob job, int failedTries, TimeSpan pause)`: due again after the pause, with this number of tries
- `Task Fail(TJob job)`: failed for good, never due again

## Rules

Namespaces:

- `AspDeck`: `WebApp`, `User`, `Place` and interfaces such as `IRoute`, `IBacklog` and `ISettings`
- `AspDeck.Ingredient`: every ingredient of this package except `Routes`
- `AspDeck.Route`: `Routes`, `Get` and the other verbs, `Closed`, `Open`, `RouteGroup`, `RouteEnvelope`
- `AspDeck.Http`: the classes for `.Taking(…)` and `.Responding(…)`
- `AspDeck.Login`: `BasicAuthLogin`, `JoinedLogin`. `AspDeck.Access`: `RoleAccess`, `EveryoneAccess`. `AspDeck.Setting`: `AppSettings`
- `Microsoft.Extensions.Hosting`: `RunAsync`. `OneOf`: `OneOf<…>`, whose package comes with AspDeck

What stops the start, with an exception that says why:

- A setting without a fallback is missing.
- A `Get` or `Delete` takes a record or a `JsonBody`.
- A `Closed` is inside another `Closed`.
- A route takes a `User` and is open to everyone.
- The path lacks the placeholder that a `RouteValue` names.

What the analyzer in the package reports:

- `DECK1`, warning: a `Get` or `Delete` takes a record that only a body could fill.
- `DECK2`, warning: a record has rules such as `[Range]` but no `[ValidatableType]`, so nothing checks them.
- `DECK3`, error: a lambda of a `Cycle` or `Jobs` drops a `Task`. Return it or await it.

What else to know:

- Ingredients stand in any order. Calls of `builder` and `app` go into an `AsIngredient`.
- A missing or unreadable JSON value, a number too, gets 400 before your code runs. A default makes it optional: `string? Note = null`.
- Rules such as `[Range]` need three things, and then a broken one gets 400: `[ValidatableType]` of
  `Microsoft.Extensions.Validation` at the record, `new AsIngredient(builder => builder.Services.AddValidation())`, and
  `<NoWarn>$(NoWarn);ASP0029</NoWarn>` in the project.
- `settings.Value("Shop:Url")` reads a text that must be there, and `settings.Value("Orders:Limit", 5)` a number with a
  fallback.
- Secrets go into user secrets (`Login:Secret`) or environment variables (`Login__Secret`), never into code or `wwwroot`.
- `User` is a record of `Guid Id`, `string Name` and `string Email`. A class of your own with that name hides it.
- `BasicAuthLogin` knows one client, whose id is the `Name`, and no roles. `Roles` adds them.
- `BasicAuthLogin` sends the secret with each request, so production needs HTTPS.
- Behind a proxy that ends HTTPS, `Https` without a `ReverseProxy` redirects forever.
- Each server runs each `Cycle` and all `Jobs`, unless they have `.WithTurns(…)` with an `ITurns` of yours.
- A job may run twice after a crash. Give it an id by which the receiver knows it again.

## More

- Packages: [AspDeck.OpenId](https://www.nuget.org/packages/AspDeck.OpenId) for a login at a provider,
  [AspDeck.OpenApi](https://www.nuget.org/packages/AspDeck.OpenApi) for a description of the routes,
  [AspDeck.Eluvion](https://www.nuget.org/packages/AspDeck.Eluvion) for use cases,
  [AspDeck.Azure](https://www.nuget.org/packages/AspDeck.Azure) for its log,
  [AspDeck.Testing](https://www.nuget.org/packages/AspDeck.Testing) for tests in memory
- [Reference of all classes](https://github.com/Meerownymous/AspDeck/blob/main/docs/reference.md) and a [guide for a first app](https://github.com/Meerownymous/AspDeck/blob/main/README.md)
- [Routes](https://github.com/Meerownymous/AspDeck/blob/main/docs/routes.md), [logins and roles](https://github.com/Meerownymous/AspDeck/blob/main/docs/logins.md), [settings](https://github.com/Meerownymous/AspDeck/blob/main/docs/settings.md),
  [errors and logs](https://github.com/Meerownymous/AspDeck/blob/main/docs/errors-and-logs.md), [frontend](https://github.com/Meerownymous/AspDeck/blob/main/docs/frontend.md)
- [Production](https://github.com/Meerownymous/AspDeck/blob/main/docs/production.md), [cycles](https://github.com/Meerownymous/AspDeck/blob/main/docs/cycles.md), [jobs](https://github.com/Meerownymous/AspDeck/blob/main/docs/jobs.md),
  [middleware](https://github.com/Meerownymous/AspDeck/blob/main/docs/middleware.md), [tests](https://github.com/Meerownymous/AspDeck/blob/main/docs/tests.md)
