# A route takes its answer as an object

## Decision

`Get`, `Post`, `Put`, `Patch` and `Delete` take an `IHttpAnswer`. It returns the function that ASP.NET calls, and adds
what this function needs to the endpoint:

```csharp
public interface IHttpAnswer
{
    Delegate Function();
    void Configure(RouteHandlerBuilder endpoint);
}
```

You can still pass a function, and it becomes an `AsHttpAnswer`. A `Get` also takes a list, as an
`IAsyncEnumerable<object>`:

```csharp
new Get("/orders", orders.All())
```

## Why

A package may bring answers that AspDeck doesn't know. One example is the answer for the use cases of
[Eluvion](0050-a-package-answers-with-a-use-case.md).

## Consequences

- The app reads the list again for each request, and stops when the caller leaves.
- A route asks its answer for the function once.
- If an answer fails, the app [does not start](0002-an-app-put-together-wrong-does-not-start.md), and the message names
  the route.
- With a list, C# loses the class of the items, so the [description](0030-an-app-describes-its-routes.md) names a list
  without its fields. With a function it names them: `new Get("/orders", orders.All)`.
- A list of values such as `int` needs a function too.
- A `Task` or an array does not compile. Return it from a function.

## Rejected

- Only a function: it has no place for what an answer adds to its endpoint, such as a status in the description.
- An `IEnumerable<object>` as well: it blocks a thread while a database answers, and C# could not choose if a list is
  both.
- Looking up the class of the list at run time: AspDeck leaves such questions to the compiler.
