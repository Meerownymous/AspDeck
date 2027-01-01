# A common refusal has a usual answer

## Decision

`AspDeck.Eluvion` answers the common refusals of Eluvion: `NoSuch` with 404, `Unacceptable` with 422, `Forbidden` with
403 and `Conflict` with 409. A route leaves them out if they come last in its `OneOf`:

```csharp
.Responding(new Ok200())
```

The body is the `Content()` of the refusal, a text as it is and everything else as JSON.

An app replaces an answer, or adds one to an `IRefusal` of its own:

```csharp
new RefusalAnswers(new AnswerTo<SoldOut>(new Conflict409()))
```

## Why

Every route repeated the same 404. Now it names only what is special about it.

## Consequences

- A route can still name its own answer to a refusal.
- An app can't remove a usual answer.
- An outcome that is no `IRefusal` needs an answer at the route, or it doesn't compile.
- The compiler can't see if an `IRefusal` has an answer. `DECK1003_UnansweredRefusal` reports that, and the app doesn't
  start.
- The rule only checks an app of a single project, because an error must never stop a correct app. Of any other app, it
  can't see every answer.
- A content sends only what its declared class has.
- A new kind of refusal in Eluvion needs an answer here, in `UsualCaseAnswer` and in `UnansweredRefusalRule`.
- `AspDeck` still doesn't know Eluvion. Its rule only compares names.

## Rejected

- The usual answers as an ingredient of each app: an app could forget it.
- An answer inside the refusal: a use case knows nothing about HTTP.
- Usual answers between other outcomes: the route would no longer show which answer belongs to which outcome.
