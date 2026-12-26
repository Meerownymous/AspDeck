# A part names its place

## Decision

Each part of an app names the place where it acts on a request. AspDeck fixes the order of the places and sorts the
parts by it. The order in which a developer hands parts to the app has no meaning.

Two parts at one place are independent of each other. If one needs the other to run first, the developer joins both
into one part, which fixes their order.

## Why

We want an app to work in whatever order we put its parts together. In 0.6.0 a valid login gets 401 if `BasicAuth`
comes behind `Routes`. `ConsoleErrorLog` behind `Routes` logs no error. Neither case gives a hint.

## Consequences

- A part of an app's own names its place too.
- AspDeck promises no order for two parts at one place.

## Rejected

- The order of the constructor for parts at one place: it brings back the order we want to be free of.
- Relations such as "after authentication", sorted as a graph: a contradiction shows only once the app starts.
