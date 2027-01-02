# AspDeck

With AspDeck you build an ASP.NET Core web app from objects. You give a `WebApp` its ingredients, and `Routes` is one of
them. AspDeck needs .NET 10.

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
        new RouteGroup("/todos",
            // The app sends what the function returns: 200 with JSON.
            new Get("/", () => todos.All()),
            // One answer per outcome, in the order of the OneOf.
            new Get("/{id}")
                .Taking(new RouteValue<Guid>("id"))
                .Responding(todos.Search, new Ok200(), new NotFound404()),
            // You have to log in to use the routes in here.
            new Closed(
                new BasicAuthLogin(settings.Section("Login")),
                new Post("/")
                    .Taking(new JsonBody<NewTodo>())
                    .Responding(todos.Add, new Created201())
            )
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

Lower-case names such as `todos`, `team` or `smtp` are your own objects.

| What you want in a `WebApp` | Code |
| --- | --- |
| choose one or several addresses for the app | `new Url("http://localhost:5001")` |
| add routes | `new Routes(new Get("/hello", () => "Hello!"))` |
| let everyone read the files in `wwwroot` | `new StaticFiles("/", "wwwroot")` |
| send `index.html` if no route has the path | `new FallbackPage("/", "index.html").Except("/api")` |
| redirect to HTTPS, and turn on HSTS | `new Https()` |
| trust the forwarded headers of this proxy | `new ReverseProxy("10.0.0.4")` |
| write enums in camelCase in the JSON | `new JsonRules(new CamelCaseEnums())` |
| choose what the app sends after an exception, instead of a 500 | `new OnError(exception => Results.Text("Try again.", statusCode: 503))` |
| do some work when the app starts, and again after each pause | `new Cycle("cleanup", TimeSpan.FromMinutes(10)).Doing(cancel => todos.CleanUp(cancel))` |
| do some work every night at three, in your time zone | `new Cycle("cleanup").DailyAt(new TimeOnly(3, 0), zone).Doing(cancel => todos.CleanUp(cancel))` |
| do stored jobs. The app looks for new ones every 5 s and tries each job up to 14 times | `new Jobs<Mail>("mails", mails).Doing((mail, cancel) => smtp.Send(mail, cancel))` |
| allow other websites to call the app (CORS) | `new AllowedOrigins("https://www.shop.example")` |
| limit the requests of each user or IP address | `new RequestLimit(100, TimeSpan.FromMinutes(1))` |
| give a role to one client of a `BasicAuthLogin` or an `ApiKeyLogin` | `new NamedRole("admin", settings.Value("Admin:ClientId"))` |
| add roles from your own data to those of the login | `new Roles((user, cancel) => team.Roles(user.Id, cancel))` |
| read a setting for an ingredient when the app starts, so that the log gets an error | `new LazyIngredient(() => new RequestLimit(settings.Value("Limit", 100), TimeSpan.FromMinutes(1)))` |
| add a service of ASP.NET | `new AsIngredient(builder => builder.Services.AddHttpClient())` |
| add middleware | `new AsIngredient(Place.BeforeRoute, app => app.UseRequestTimeouts())` |

| What you want in the `Routes` | Code |
| --- | --- |
| pass values from the path and the query to a function | `new Get("/todos/{id}/tags", (Guid id, int page = 1) => todos.Tags(id, page))` |
| pass a JSON body to a function | `new Put("/todos/{id}", (Guid id, NewTodo wish) => todos.Edit(id, wish))` |
| answer 200 or 404, if the function returns a `OneOf<Todo, NoSuch>` | `new Get("/todos/{id}", (Guid id) => todos.Search(id))` |
| get the logged-in user, inside a `Closed` | `new Get("/me", (User user) => user.Name)` |
| call a method that returns nothing | `new Delete("/todos").Taking().Responding(todos.Clear, new NoContent204())` |
| send 201 with the header `Location` | `new Post("/todos").Taking(new JsonBody<NewTodo>()).Responding(todos.Create, todo => TypedResults.Created($"/todos/{todo.Id}", todo))` |
| put several routes under the same path | `new RouteGroup("/admin", new Get("/users", () => team.Users()))` |
| only allow users with a role, inside a `Closed` | `new Open(new RoleAccess("admin"), new Delete("/todos/{id}", (Guid id) => todos.Remove(id)))` |
| open a route to everyone, inside a `Closed` | `new Open(new EveryoneAccess(), new Get("/help", () => "Ask us"))` |
| limit the requests to one route | `new Get("/report", () => todos.Report()).Limited(10, TimeSpan.FromMinutes(1))` |
| let your hoster ask whether the app works, over HTTP too and without a limit | `new Get("/health", () => "ok").Unredirected().Unlimited()` |
| let several clients log in, each with its own secret | `new Closed(new JoinedLogin(new BasicAuthLogin(settings.Section("Shop")), new BasicAuthLogin(settings.Section("Admin"))), new Get("/me", (User user) => user.Name))` |
| let a program log in with an API key, here from the setting `Keys:Warehouse` | `new Closed(new ApiKeyLogin("Warehouse", settings.Section("Keys")), new Get("/stock", () => shop.Stock()))` |

You can give one or several routes to `Closed`, `Open`, `RouteGroup`, `Limited`, `Unlimited` and `Unredirected`.

| For `.Taking(…)` and `.Responding(…)` | Classes |
| --- | --- |
| take up to five values, in the order of the method's parameters | `RouteValue<T>`, `QueryValue<T>`, `RouteEnum<T>`, `JsonBody<T>`, `Base64Body`, `JsonText<T>`, `LoggedInUser` |
| take 7 if the query has no `days`, and refuse a number outside of 1 to 365 with a 400 | `.Taking(new QueryValue<int>("days", 7).Ranged(1, 365))` |
| send the outcome as JSON | `Ok200`, `Created201`, `Unprocessable422` |
| send no body | `NoContent204`, `NotFound404`, `Conflict409`, `Unavailable503` |
| refuse a body above 10 KB with a 413 | `.Taking(new JsonBody<NewTodo>().SizeLimited(10_000))` |

The method in `.Responding(…)` can return a `Task`. It can also take a `CancellationToken` as its last parameter.

For `Jobs`, you write your own `IBacklog<TJob>`. It has these methods, and the last parameter of each one is
`CancellationToken cancel = default`:

- `Task<IReadOnlyList<DueJob<TJob>>> DueJobs()`: returns the jobs to do now, each as a
  `new DueJob<TJob>(job, failedTries)`
- `Task End(TJob job)`: the job is done and is never due again
- `Task Postpone(TJob job, int failedTries, TimeSpan pause)`: the job is due again after the pause. Store the number of
  failed tries
- `Task Fail(TJob job)`: the job has failed for good and is never due again

## Rules

Namespaces:

- `AspDeck`: `WebApp`, `User`, `Place` and interfaces such as `IRoute`, `IBacklog` and `ISettings`
- `AspDeck.Ingredient`: every ingredient of this package except `Routes`
- `AspDeck.Route`: `Routes`, `Get` and the other verbs, `Closed`, `Open`, `RouteGroup`, `RouteEnvelope`
- `AspDeck.Http`: the classes for `.Taking(…)` and `.Responding(…)`
- `AspDeck.Login`: `BasicAuthLogin`, `ApiKeyLogin`, `JoinedLogin`. `AspDeck.Access`: `RoleAccess`, `EveryoneAccess`. `AspDeck.Setting`:
  `AppSettings`
- `AspDeck.Feature`: `CamelCaseEnums`, `NoLogging` and the other features
- `Microsoft.Extensions.Hosting`: `RunAsync`. `OneOf`: `OneOf<…>`. `Replycate`: `NoSuch`, `Conflict` and the other outcomes. Both packages come with AspDeck

The app doesn't start in these cases, and the exception tells you why:

- A setting is missing and has no fallback.
- A `Get` or `Delete` takes a record or a `JsonBody`.
- Two `ApiKeyLogin` with different names have the same key.
- A `Closed` is inside another `Closed`.
- A route takes a `User` and is open to everyone.
- A `RouteValue` asks for a placeholder that the path doesn't have.
- A `Cycle` or `Jobs` has no `.Doing(…)`, or more than one.
- Two `Cycle` with `.WithTurns(…)` have the same name, or two `Jobs`.

The package also has an analyzer. It reports:

- `DECK1001_UnfillableRecord`, warning: a `Get` or `Delete` takes a record or a `Base64Body`, and has no body to fill it.
- `DECK1002_DroppedTask`, error: a lambda of a `Cycle` or `Jobs` ignores a `Task`. Return it or await it.
- `DECK1003_UnansweredRefusal`, error: a route leaves an `IRefusal` of your app without an answer.

What else you should know:

- You can list the ingredients in any order. If you need to call `builder` or `app`, do it in an `AsIngredient`.
- If a JSON value is missing or can't be read, the client gets 400 before your code runs. The same goes for a number
  and for a null in a list: `{"names": [null]}`.
  Give a value a default to make it optional: `string? Note = null`. A number in a property with `init` is 0 if it is
  missing, so mark it `required`.
- You can write rules into a record: `record NewTodo([MaxLength(80)] string Title)`. If a value breaks a rule, the
  client gets 400 before your code runs. All you need is `using System.ComponentModel.DataAnnotations;`.
- `settings.Value("Shop:Url")` reads a text, and the setting has to exist. `settings.Value("Orders:Limit", 5)` reads a
  number and returns 5 if the setting is missing. `settings.Value("Orders:Limit", 5).Ranged(1, 100).Value()`
  only takes a number from 1 to 100.
- Put secrets into user secrets (`Login:Secret`) or environment variables (`Login__Secret`). Never put them into your
  code or into `wwwroot`.
- `User` is a record with `Guid Id`, `string Name` and `string Email`. If you have your own class called `User`, it
  hides this one.
- `BasicAuthLogin` only knows one client. The id of the client is the `Name` of the `User`. The login has no roles, but
  you can add them with `NamedRole` or `Roles`.
- With `BasicAuthLogin` and `ApiKeyLogin`, the client sends the secret with each request. So you need HTTPS in production.
- If your proxy handles HTTPS and talks to the app over HTTP, add a `ReverseProxy`. Otherwise `Https` redirects forever.
- If you have several servers, each one runs every `Cycle` and all `Jobs`. To let the servers take turns, add
  `.WithTurns(…)` with your own `ITurns`.
- If the work of a `Cycle` or `Jobs` returns an `IRefusal`, it has failed. An `async mail => { await …; }` drops the refusal,
  so write `mail => …`.
- After a crash, a job may run twice. Give each job an id, so the receiver can see that it already got this one.

## More

- Packages: [AspDeck.OpenId](https://www.nuget.org/packages/AspDeck.OpenId) to log in at a provider,
  [AspDeck.OpenApi](https://www.nuget.org/packages/AspDeck.OpenApi) to describe the routes,
  [AspDeck.Eluvion](https://www.nuget.org/packages/AspDeck.Eluvion) for use cases,
  [AspDeck.Azure](https://www.nuget.org/packages/AspDeck.Azure) to write the log to Azure App Service,
  [AspDeck.Testing](https://www.nuget.org/packages/AspDeck.Testing) to test an app in memory,
  [AspDeck.Snippers.Harsh](https://www.nuget.org/packages/AspDeck.Snippers.Harsh) or
  [AspDeck.Snippers.Tolerant](https://www.nuget.org/packages/AspDeck.Snippers.Tolerant) to check the style of the app,
  [AspDeck.Templates](https://www.nuget.org/packages/AspDeck.Templates) to tell a coding agent how to write an app
- [Reference of all classes](https://github.com/Meerownymous/AspDeck/blob/main/docs/reference.md) and a [guide for a first app](https://github.com/Meerownymous/AspDeck/blob/main/README.md)
- [Routes](https://github.com/Meerownymous/AspDeck/blob/main/docs/routes.md), [logins and roles](https://github.com/Meerownymous/AspDeck/blob/main/docs/logins.md), [settings](https://github.com/Meerownymous/AspDeck/blob/main/docs/settings.md),
  [errors and logs](https://github.com/Meerownymous/AspDeck/blob/main/docs/errors-and-logs.md), [frontend](https://github.com/Meerownymous/AspDeck/blob/main/docs/frontend.md)
- [Production](https://github.com/Meerownymous/AspDeck/blob/main/docs/production.md), [cycles](https://github.com/Meerownymous/AspDeck/blob/main/docs/cycles.md), [jobs](https://github.com/Meerownymous/AspDeck/blob/main/docs/jobs.md),
  [middleware](https://github.com/Meerownymous/AspDeck/blob/main/docs/middleware.md), [tests](https://github.com/Meerownymous/AspDeck/blob/main/docs/tests.md)
