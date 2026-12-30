# A route takes its answer as an object

## Decision

`Get`, `Post`, `Put`, `Patch` and `Delete` take an `IHttpAnswer`. It gives the function that ASP.NET calls, and adds
what it needs to the endpoint:

```csharp
public interface IHttpAnswer
{
    Delegate Function();
    void Configure(RouteHandlerBuilder endpoint);
}
```

A function works as before, and becomes an `AsHttpAnswer`. A `Get` takes a list too, as an `IAsyncEnumerable<object>`:

```csharp
new Get("/orders", orders.All())
```

## Why

We want a package to bring answers that AspDeck does not know, such as one for the use cases of
[Eluvion](0003-an-app-joins-aspdeck-apia-and-eluvion.md).

## Consequences

- The app reads the list anew at each request, and stops once the caller leaves.
- A route asks its answer for the function once.
- If an answer fails, the app [does not start](0002-an-app-put-together-wrong-does-not-start.md), and the message names the
  route.
- C# loses the class of the items here. The [description](0030-an-app-describes-its-routes.md) names a list without its
  fields. With a function it names them: `new Get("/orders", orders.All)`.
- A list of values such as `int` needs a function too.
- A `Task` or an array does not compile. A function gives it.

## Rejected

- A function alone: it has no place for what an answer adds to its endpoint, such as a status in the description.
- An `IEnumerable<object>` beside it: it holds a thread while a database answers, and C# could not choose for a list that
  is both.
- A question for the class of the list at run time: AspDeck leaves such questions to the compiler.
