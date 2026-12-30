# A route names an answer for each outcome

## Decision

A route names what it takes, the method it calls and the answer to each outcome:

```csharp
new Put("/todos/{id}")
    .Taking(new RouteValue<Guid>("id"), new JsonBody<NewTodo>())
    .Responding(todoRepo.Edit, new Ok200(), new NotFound404())
```

The method belongs to any object. This is the [first choice](0042-a-route-names-http-only-for-another-status-than-200.md)
for several outcomes. They are a `OneOf`, so `AspDeck` references that package, the one exception to [ADR 0010](0010-a-package-of-its-own-needs-a-foreign-one.md).

An `IRequestValue` is what a route takes, and an `ICaseAnswer` answers one outcome. An app can write its own.

## Why

We want to see every answer at the route, and a forgotten one to break the build. The method stays free of HTTP.

## Consequences

- A route takes up to five values and answers up to six outcomes.
- A method that returns nothing takes one answer, and one with a body stops the start.
- A request that ASP.NET refuses for a function gets the same answer here, and the method does not run.
- `AddValidation` of ASP.NET checks these values too, by [ADR 0051](0051-aspnet-validates-a-json-body.md).
- No method, two answers or a `Get` with `JsonBody`
  [stop the start](0002-an-app-put-together-wrong-does-not-start.md).
- `Ok200` has its status in its name, beside the `Ok` of ASP.NET.
- `Created201` sends no `Location`. A function with a [typed result](0042-a-route-names-http-only-for-another-status-than-200.md)
  does, first:
  `.Responding(orders.Add, order => TypedResults.Created($"/orders/{order.Id}", order), new Conflict409())`.
  One outcome takes the function alone.

## Rejected

- A union of our own: use cases of an app return a `OneOf` already.
- `new Created201<Order>(…)` for the address: the route would repeat the type that its method names.
- A list of answers: the compiler would not count them.
- One smart on `IRoute`: it would compile on a `RouteGroup`.
