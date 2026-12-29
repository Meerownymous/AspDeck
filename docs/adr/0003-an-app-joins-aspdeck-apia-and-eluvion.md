# An app joins AspDeck, Apia and Eluvion

## Decision

AspDeck references neither Apia nor Eluvion. A route takes a function or
[an answer](0048-a-route-takes-its-answer-as-an-object.md), and an app calls its use case in the function:
`wish => useCase.Yield(wish)`. A route can also [name a method](0049-a-route-names-an-answer-for-each-outcome.md) of any
object. Where AspDeck needs something kept, it declares an interface, and the app implements it.

## Why

We want an app to choose its storage and the form of its use cases by itself. Names in Eluvion still move, and we do
not want each such change to break AspDeck.

## Consequences

- A use case without Eluvion works the same way.
- An app writes one short lambda for each use case it offers.
- The three libraries meet in an app or an example alone.

## Rejected

- A route that takes an `IUseCase`: every app with AspDeck would depend on a version of Eluvion.
- A package `AspDeck.Eluvion` now: it can follow later without a change to AspDeck.
