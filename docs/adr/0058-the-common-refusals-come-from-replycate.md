# The common refusals come from Replycate

Amends [ADR 0057](0057-a-common-refusal-has-a-usual-answer.md).

## Decision

`AspDeck.Eluvion` answers the refusals of [Replycate](https://github.com/Meerownymous/Replycate), which Eluvion brings
along. `Incomplete` is new and gets a 409, like `Conflict`. An app writes `using Replycate;` and no longer
`using Eluvion.Refusal;`.

## Why

Apia answers with the same refusals when something is missing or not complete yet. So a route can answer what a read
returns, and nobody has to translate it.

A 409 says that the request is fine but doesn't fit the state of the thing. That is true for an upload that still lacks a
part, and the client can try again later.

## Consequences

- A new kind of refusal in Replycate needs an answer here, in `UsualCaseAnswer` and in `UnansweredRefusalRule`.
- The package needs Eluvion 0.5.0 or later.
- `AspDeck` itself still references neither Eluvion nor Replycate. Its rule only compares names.

## Rejected

- 404 for `Incomplete`: the client couldn't tell an unfinished upload from one that doesn't exist.
- 503 for `Incomplete`: it says that the server has a problem.
- A reference from `AspDeck` to Replycate: a route without use cases needs no refusals.
