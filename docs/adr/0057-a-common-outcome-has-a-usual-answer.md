# A common outcome has a usual answer

## Decision

A use case after `.Taking(…)` is an HTTP answer. It gives each outcome its usual answer:

```csharp
new Post("/todos", new TodoCreation(todos).Taking(new JsonBody<NewTodo>()))
```

| Outcome | Usual answer |
| --- | --- |
| a plain value | 200 with the value |
| `Done`, `Created`, `Accepted` | 200, 201, 202 |
| a refusal of [ADR 0058](0058-the-common-outcomes-come-from-replycate.md) | its status with its `Content()` |

An app replaces an answer, or adds one to an `IRefusal` of its own:

```csharp
new RefusalAnswers(new AnswerTo<SoldOut>(new Conflict409()))
```

## Why

Every route repeated the same answers. Now `.Responding(…)` only says what is special about a route.

## Consequences

- `.Responding(…)` can leave out the refusals at the end.
- An app can't remove a usual answer.
- A `OneOf` has at most one plain value. For a second one, `DECK1003_UnansweredRefusal` reports an error, and the app
  doesn't start.
- The same happens for an `IRefusal` without an answer. The rule only reports it in an app of a single project, because
  it can't see every answer of another app.
- A body sends only what its declared class has.
- `AspDeck` still doesn't know Eluvion. Its rule only compares names.

## Rejected

- The usual answers as an ingredient of each app: an app could forget it.
- An answer inside the refusal: a use case knows nothing about HTTP.
- 200 for every plain value of a `OneOf`: a refused order would look like a success.
- A compile error for the second plain value: C# has no constraint that says what a type is not.
