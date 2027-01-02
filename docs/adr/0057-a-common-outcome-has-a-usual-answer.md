# A common outcome has a usual answer

## Decision

A function of a route and a use case after `.Taking(…)` give each outcome its
[usual answer](../use-cases.md#the-usual-answer-to-an-outcome):

```csharp
new Get("/todos/{id}", (Guid id) => todos.Search(id))
new Post("/todos", new TodoCreation(todos).Taking(new JsonBody<TodoCreation.Wish>()))
```

The common outcomes come from [Replycate](https://github.com/Meerownymous/Replycate). `Incomplete` gets a 409, like
`Conflict`.

An app replaces an answer, or adds one to an `IRefusal` of its own:

```csharp
new RefusalAnswers(new AnswerTo<SoldOut>(new Conflict409()))
```

## Why

`.Responding(…)` only says what is special about a route.

A 409 says that the request is fine but doesn't fit the state of the thing. An unfinished upload is one.

## Consequences

- A `OneOf` has at most one plain value. For a second one, `DECK1003_UnansweredRefusal` reports an error, and the app
  doesn't start.
- The same happens for an `IRefusal` without an answer. The rule only reports it in an app of a single project, because
  it can't see every answer of another app.
- A new outcome in Replycate needs an answer in `GoodCaseAnswer`, or in `UsualCaseAnswer` and `UnansweredRefusalRule`.
- `AspDeck` references Replycate, but not Eluvion.

## Rejected

- The usual answers as an ingredient of each app: an app could forget it.
- An answer inside the refusal: a use case knows nothing about HTTP.
- 200 for every plain value of a `OneOf`: a refused order would look like a success.
- 404 for `Incomplete`: the client couldn't tell an unfinished upload from one that doesn't exist.
- 503 for `Incomplete`: it says that the server has a problem.
- A list of answers for `.Responding(…)`: the compiler would not count them.
- `.Responding(…)` on `IRoute`: it would compile on a `RouteGroup`.
