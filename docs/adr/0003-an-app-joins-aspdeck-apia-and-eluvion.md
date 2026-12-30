# An app connects AspDeck with Apia and Eluvion

## Decision

AspDeck references neither Apia nor Eluvion. A route takes a function or
[an answer](0048-a-route-takes-its-answer-as-an-object.md), and an app calls its use case in the function:
`wish => useCase.Yield(wish)`. A route can also [name a method](0049-a-route-names-an-answer-for-each-outcome.md) of any
object. The package `AspDeck.Eluvion` [answers with a use case](0050-a-package-answers-with-a-use-case.md) of Eluvion.

If AspDeck needs something stored, it declares an interface, and the app implements it.

## Why

Each app should choose its own storage and the form of its use cases. Eluvion still renames things, and each new name
would otherwise break AspDeck.

## Consequences

- A use case without Eluvion works the same way.
- An app without `AspDeck.Eluvion` writes one short lambda for each use case it offers.
- Only an app or an example uses Apia together with the other two.

## Rejected

- A route that takes an `IUseCase`: every app with AspDeck would depend on a version of Eluvion.
