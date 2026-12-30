# A route names an answer for each outcome

## Decision

A route names what it takes, the method it calls and the answer to each outcome:

```csharp
new Put("/todos/{id}")
    .Taking(new RouteValue<Guid>("id"), new JsonBody<NewTodo>())
    .Responding(todoRepo.Edit, new Ok200(), new NotFound404())
```

The method can belong to any object. This is the
[first choice](0042-a-route-names-http-only-for-another-status-than-200.md) for several outcomes. They are a `OneOf`, so
`AspDeck` references that package, the one exception to [ADR 0010](0010-a-package-of-its-own-needs-a-foreign-one.md).

An `IRequestValue` is what a route takes, and an `ICaseAnswer` answers one outcome. An app can write its own.

## Why

You see every answer at the route, and the build fails if you forget one. The method stays free of HTTP.

## Consequences

- A route takes up to five values and answers up to six outcomes.
- A method that returns nothing takes one answer. If that answer has a body, the app doesn't start.
- A request that ASP.NET refuses for a function gets the same answer here, and the method does not run.
- ASP.NET checks the [rules of these values](0051-aspnet-validates-a-json-body.md).
- With no method, two answers or a `Get` with `JsonBody`, an app
  [doesn't start](0002-an-app-put-together-wrong-does-not-start.md).
- `Ok200` has its status in its name, because ASP.NET has an `Ok`.
- `Created201` sends no `Location`. A function with a
  [typed result](0042-a-route-names-http-only-for-another-status-than-200.md) does, as the first answer:
  `.Responding(orders.Add, order => TypedResults.Created($"/orders/{order.Id}", order), new Conflict409())`. With a
  single outcome, pass only the function.

## Rejected

- Our own union: use cases already return a `OneOf`.
- `new Created201<Order>(…)` for the address: the route would repeat the type from its method.
- A list of answers: the compiler would not count them.
- One smart on `IRoute`: it would compile on a `RouteGroup`.
